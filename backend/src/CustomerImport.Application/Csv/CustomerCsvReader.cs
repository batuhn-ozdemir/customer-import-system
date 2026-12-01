using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using CustomerImport.Application.Exceptions;
using CustomerImport.Application.Models;

namespace CustomerImport.Application.Csv;

public class CustomerCsvReader
{
    private static readonly string[] RequiredHeaders =
    {
        "customerid", "firstname", "lastname", "nationalid",
        "email", "phone", "birthdate", "createddate"
    };

    // "Customer ID" / "customer_id" / "CustomerId" hepsini aynı kolon saydık
    private static string Normalize(string header) =>
        header.Trim().Replace(" ", "").Replace("_", "").ToLowerInvariant();

    public async IAsyncEnumerable<ParsedRow> ReadAsync(
        Stream stream, [EnumeratorCancellation] CancellationToken ct)
    {
        // detectEncodingFromByteOrderMarks: BOM'lu dosyalarda ilk başlık bozulmasın
        using var reader = new StreamReader(stream, Encoding.UTF8, true, 81920, leaveOpen: true);

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            DetectDelimiter = true,                       // , ; | veya tab
            TrimOptions = TrimOptions.Trim,
            PrepareHeaderForMatch = args => Normalize(args.Header),
            // Eksik kolon / bozuk tırnak durumunda exception atma, satırı validator yakalasın
            MissingFieldFound = null,
            BadDataFound = null,
            HeaderValidated = null
        };

        using var csv = new CsvReader(reader, config);

        if (!await csv.ReadAsync())
            throw new InvalidFileException("CSV dosyası boş.");

        csv.ReadHeader();

        var headers = csv.HeaderRecord!.Select(Normalize).ToHashSet();
        var missing = RequiredHeaders.Where(h => !headers.Contains(h)).ToList();
        if (missing.Count > 0)
            throw new InvalidFileException($"CSV başlığında eksik kolon(lar) var: {string.Join(", ", missing)}");

        while (await csv.ReadAsync())
        {
            ct.ThrowIfCancellationRequested();

            var data = new CustomerRow(
                csv.GetField("customerid"),
                csv.GetField("firstname"),
                csv.GetField("lastname"),
                csv.GetField("nationalid"),
                csv.GetField("email"),
                csv.GetField("phone"),
                csv.GetField("birthdate"),
                csv.GetField("createddate"));

            // Parser.Row = dosyadaki satır numarası (başlık 1. satır)
            yield return new ParsedRow(
                csv.Parser.Row,
                data,
                csv.Parser.RawRecord.TrimEnd('\r', '\n'));
        }
    }

    // Toplam kayıt sayısı için hızlı ön sayım (satır satır, belleğe almaz)
    public async Task<int> CountRecordsAsync(Stream stream, CancellationToken ct)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, true, 81920, leaveOpen: true);

        var count = 0;
        while (await reader.ReadLineAsync(ct) is { } line)
        {
            if (!string.IsNullOrWhiteSpace(line)) count++;
        }

        return Math.Max(0, count - 1); // başlık satırını çıkar
    }
}