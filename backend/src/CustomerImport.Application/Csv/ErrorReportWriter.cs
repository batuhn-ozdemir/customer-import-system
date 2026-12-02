using System.Text;
using CustomerImport.Domain.Entities;

namespace CustomerImport.Application.Csv;

public class ErrorReportWriter
{
    public async Task WriteAsync(
        Stream output, IAsyncEnumerable<ImportError> errors, CancellationToken ct)
    {
        // BOM'lu UTF-8: Excel Türkçe karakterleri doğru açsın
        await using var writer = new StreamWriter(output, new UTF8Encoding(true), 81920, leaveOpen: true);

        await writer.WriteLineAsync("Row Number,Error Type,Error Message,Raw Data");

        await foreach (var e in errors.WithCancellation(ct))
        {
            await writer.WriteLineAsync(string.Join(',',
                e.RowNumber,
                e.ErrorType,
                Escape(e.ErrorMessage),
                Escape(e.RawData)));
        }

        await writer.FlushAsync(ct);
    }

    private static string Escape(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        return value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;
    }
}