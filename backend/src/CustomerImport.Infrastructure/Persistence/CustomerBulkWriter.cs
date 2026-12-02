using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace CustomerImport.Infrastructure.Persistence;

public class CustomerBulkWriter : ICustomerBulkWriter
{
    private const string CreateStagingSql = """
        CREATE TEMP TABLE customers_staging (
            row_no          integer NOT NULL,
            customer_number varchar(50),
            first_name      varchar(100),
            last_name       varchar(100),
            national_id     varchar(11),
            email           varchar(200),
            phone           varchar(30),
            birth_date      timestamptz,
            created_date    timestamptz
        ) ON COMMIT DROP;
        """;

    private const string CopySql = """
        COPY customers_staging
            (row_no, customer_number, first_name, last_name, national_id, email, phone, birth_date, created_date)
        FROM STDIN (FORMAT BINARY)
        """;

    // ORDER BY: aynı kimlikte dosyadaki ilk satır kazanır + job'lar aynı sırayla kilitlediği için deadlock olmaz
    private const string InsertSql = """
        INSERT INTO customers
            ("CustomerNumber", "FirstName", "LastName", "NationalId", "Email", "Phone",
             "BirthDate", "CreatedDate", "ImportJobId", "ImportedAt")
        SELECT customer_number, first_name, last_name, national_id, email, phone,
               birth_date, created_date, @jobId, now()
        FROM customers_staging
        ORDER BY national_id, row_no
        ON CONFLICT ("NationalId") DO NOTHING
        RETURNING "NationalId";
        """;

    private readonly AppDbContext _db;

    public CustomerBulkWriter(AppDbContext db) => _db = db;

    public async Task<BulkInsertResult> InsertAsync(
        Guid jobId, IReadOnlyList<ValidRow> rows, CancellationToken ct)
    {
        if (rows.Count == 0)
            return new BulkInsertResult(0, Array.Empty<ValidRow>());

        var conn = (NpgsqlConnection)_db.Database.GetDbConnection();
        await _db.Database.OpenConnectionAsync(ct);

        try
        {
            await using var tx = await conn.BeginTransactionAsync(ct);

            await using (var cmd = new NpgsqlCommand(CreateStagingSql, conn, tx))
                await cmd.ExecuteNonQueryAsync(ct);

            await using (var writer = await conn.BeginBinaryImportAsync(CopySql, ct))
            {
                foreach (var r in rows)
                {
                    var c = r.Customer;
                    await writer.StartRowAsync(ct);
                    await writer.WriteAsync(r.RowNumber, NpgsqlDbType.Integer, ct);
                    await writer.WriteAsync(c.CustomerNumber, NpgsqlDbType.Varchar, ct);
                    await writer.WriteAsync(c.FirstName, NpgsqlDbType.Varchar, ct);
                    await writer.WriteAsync(c.LastName, NpgsqlDbType.Varchar, ct);
                    await writer.WriteAsync(c.NationalId, NpgsqlDbType.Varchar, ct);
                    await writer.WriteAsync(c.Email, NpgsqlDbType.Varchar, ct);
                    await writer.WriteAsync(c.Phone, NpgsqlDbType.Varchar, ct);
                    await writer.WriteAsync(c.BirthDate, NpgsqlDbType.TimestampTz, ct);
                    await writer.WriteAsync(c.CreatedDate, NpgsqlDbType.TimestampTz, ct);
                }

                await writer.CompleteAsync(ct);
            }

            var inserted = new HashSet<string>();
            await using (var cmd = new NpgsqlCommand(InsertSql, conn, tx))
            {
                cmd.Parameters.AddWithValue("jobId", jobId);
                await using var reader = await cmd.ExecuteReaderAsync(ct);
                while (await reader.ReadAsync(ct))
                    inserted.Add(reader.GetString(0));
            }

            await tx.CommitAsync(ct);

            // Satırlar dosya sırasında. Eklenen kimliği ilk görünce "kullan", tekrar görünce mükerrer say.
            var duplicates = new List<ValidRow>();
            foreach (var r in rows)
            {
                if (!inserted.Remove(r.Customer.NationalId))
                    duplicates.Add(r);
            }

            return new BulkInsertResult(rows.Count - duplicates.Count, duplicates);
        }
        finally
        {
            await _db.Database.CloseConnectionAsync();
        }
    }
}