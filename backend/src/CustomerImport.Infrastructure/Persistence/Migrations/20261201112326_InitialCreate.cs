using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace CustomerImport.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261201112326_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "customers",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                CustomerNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                NationalId = table.Column<string>(type: "character varying(11)", maxLength: 11, nullable: false),
                Email = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                BirthDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                CreatedDate = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                ImportJobId = table.Column<Guid>(type: "uuid", nullable: false),
                ImportedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_customers", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "import_jobs",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uuid", nullable: false),
                FileName = table.Column<string>(type: "character varying(260)", maxLength: 260, nullable: false),
                StoredFilePath = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                UploadedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                StartedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                CompletedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                TotalRecords = table.Column<int>(type: "integer", nullable: false),
                ProcessedRecords = table.Column<int>(type: "integer", nullable: false),
                SuccessCount = table.Column<int>(type: "integer", nullable: false),
                ErrorCount = table.Column<int>(type: "integer", nullable: false),
                DuplicateCount = table.Column<int>(type: "integer", nullable: false),
                FailureReason = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_import_jobs", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "import_errors",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                ImportJobId = table.Column<Guid>(type: "uuid", nullable: false),
                RowNumber = table.Column<int>(type: "integer", nullable: false),
                ErrorType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                ErrorMessage = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                RawData = table.Column<string>(type: "text", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_import_errors", x => x.Id);
                table.ForeignKey(
                    name: "FK_import_errors_import_jobs_ImportJobId",
                    column: x => x.ImportJobId,
                    principalTable: "import_jobs",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_customers_NationalId",
            table: "customers",
            column: "NationalId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_import_errors_ImportJobId",
            table: "import_errors",
            column: "ImportJobId");

        migrationBuilder.CreateIndex(
            name: "IX_import_jobs_UploadedAt",
            table: "import_jobs",
            column: "UploadedAt");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "customers");

        migrationBuilder.DropTable(
            name: "import_errors");

        migrationBuilder.DropTable(
            name: "import_jobs");
    }
}
