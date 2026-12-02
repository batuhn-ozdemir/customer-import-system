using System.Text;
using CustomerImport.Application.Csv;
using CustomerImport.Application.Exceptions;
using CustomerImport.Application.Models;

namespace CustomerImport.UnitTests;

public class CustomerCsvReaderTests
{
    private const string Header = "Customer ID,First Name,Last Name,National ID,Email,Phone,Birth Date,Created Date";

    private static async Task<List<ParsedRow>> ReadAll(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var rows = new List<ParsedRow>();

        await foreach (var row in new CustomerCsvReader().ReadAsync(stream, CancellationToken.None))
            rows.Add(row);

        return rows;
    }

    private static Task<List<ParsedRow>> ReadAll(string csv)
        => ReadAll(Encoding.UTF8.GetBytes(csv));

    [Fact]
    public async Task Reads_rows_with_file_line_numbers()
    {
        var csv = $"{Header}\nC1,Ali,Veli,10000000146,ali@test.com,5551112233,1990-01-01,2024-01-01\n" +
                  "C2,Ayşe,Kaya,11111111110,ayse@test.com,5324445566,1985-03-15,2023-06-10\n";

        var rows = await ReadAll(csv);

        Assert.Equal(2, rows.Count);
        Assert.Equal(2, rows[0].RowNumber);   // başlık 1. satır
        Assert.Equal(3, rows[1].RowNumber);
        Assert.Equal("C1", rows[0].Data.CustomerId);
        Assert.Equal("Ayşe", rows[1].Data.FirstName);
    }

    [Fact]
    public async Task Header_names_are_matched_loosely()
    {
        var csv = "customer_id,first name,LAST NAME,NationalId,email,PHONE,Birth_Date,created date\n" +
                  "C1,Ali,Veli,10000000146,ali@test.com,5551112233,1990-01-01,2024-01-01\n";

        var rows = await ReadAll(csv);

        Assert.Single(rows);
        Assert.Equal("Veli", rows[0].Data.LastName);
    }

    [Fact]
    public async Task File_with_bom_is_read_correctly()
    {
        var content = $"{Header}\nC1,Ali,Veli,10000000146,ali@test.com,5551112233,1990-01-01,2024-01-01\n";
        var utf8Bom = new UTF8Encoding(true);
        var bytes = utf8Bom.GetPreamble().Concat(utf8Bom.GetBytes(content)).ToArray();

        var rows = await ReadAll(bytes);

        Assert.Single(rows);
        Assert.Equal("C1", rows[0].Data.CustomerId);
    }

    [Fact]
    public async Task Quoted_fields_may_contain_commas_and_raw_data_is_kept()
    {
        var line = "C1,Ali,\"Kaya, Jr\",10000000146,ali@test.com,5551112233,1990-01-01,2024-01-01";

        var rows = await ReadAll($"{Header}\n{line}\n");

        Assert.Equal("Kaya, Jr", rows[0].Data.LastName);
        Assert.Equal(line, rows[0].RawData);
    }

    [Fact]
    public async Task Missing_required_columns_throw()
    {
        var ex = await Assert.ThrowsAsync<InvalidFileException>(() => ReadAll("A,B,C\n1,2,3\n"));

        Assert.Contains("nationalid", ex.Message);
    }

    [Fact]
    public async Task Empty_file_throws()
    {
        await Assert.ThrowsAsync<InvalidFileException>(() => ReadAll(""));
    }

    [Fact]
    public async Task Count_ignores_header_and_blank_lines()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes($"{Header}\nr1\nr2\n\n"));

        var count = await new CustomerCsvReader().CountRecordsAsync(stream, CancellationToken.None);

        Assert.Equal(2, count);
    }
}