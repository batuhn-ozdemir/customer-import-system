using CustomerImport.Application.Csv;
using CustomerImport.Domain.Entities;
using CustomerImport.Domain.Enums;

namespace CustomerImport.UnitTests;

public class ErrorReportWriterTests
{
    private static async IAsyncEnumerable<ImportError> ToAsync(IEnumerable<ImportError> items)
    {
        foreach (var item in items)
        {
            yield return item;
            await Task.Yield();
        }
    }

    [Fact]
    public async Task Writes_header_and_escapes_special_characters()
    {
        var errors = new[]
        {
            new ImportError
            {
                RowNumber = 4,
                ErrorType = ImportErrorType.Duplicate,
                ErrorMessage = "Mükerrer, kayıt",
                RawData = "C1,\"x\""
            },
            new ImportError
            {
                RowNumber = 5,
                ErrorType = ImportErrorType.Validation,
                ErrorMessage = "Email formatı geçersiz.",
                RawData = null
            }
        };

        using var output = new MemoryStream();
        await new ErrorReportWriter().WriteAsync(output, ToAsync(errors), CancellationToken.None);

        output.Position = 0;
        using var reader = new StreamReader(output);
        var lines = (await reader.ReadToEndAsync())
            .Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal("Row Number,Error Type,Error Message,Raw Data", lines[0]);
        Assert.Equal("4,Duplicate,\"Mükerrer, kayıt\",\"C1,\"\"x\"\"\"", lines[1]);
        Assert.Equal("5,Validation,Email formatı geçersiz.,", lines[2]);
    }

    [Fact]
    public async Task Output_starts_with_utf8_bom_so_excel_reads_turkish_characters()
    {
        using var output = new MemoryStream();

        await new ErrorReportWriter().WriteAsync(output, ToAsync(Array.Empty<ImportError>()), CancellationToken.None);

        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, output.ToArray().Take(3));
    }
}