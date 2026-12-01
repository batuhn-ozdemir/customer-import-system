using CustomerImport.Domain.Enums;

namespace CustomerImport.Domain.Entities;

public class ImportError
{
    public long Id { get; set; }
    public Guid ImportJobId { get; set; }
    public int RowNumber { get; set; }
    public ImportErrorType ErrorType { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
    public string? RawData { get; set; }

    public ImportJob? ImportJob { get; set; }
}