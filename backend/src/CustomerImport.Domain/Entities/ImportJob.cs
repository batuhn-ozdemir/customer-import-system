using CustomerImport.Domain.Enums;

namespace CustomerImport.Domain.Entities;

public class ImportJob
{
    public Guid Id { get; set; }                 // benzersiz işlem numarası
    public string FileName { get; set; } = string.Empty;
    public string StoredFilePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; }

    public ImportStatus Status { get; set; } = ImportStatus.Pending;
    public DateTime? StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public int TotalRecords { get; set; }
    public int ProcessedRecords { get; set; }
    public int SuccessCount { get; set; }
    public int ErrorCount { get; set; }
    public int DuplicateCount { get; set; }

    public string? FailureReason { get; set; }

    public List<ImportError> Errors { get; set; } = new();
}