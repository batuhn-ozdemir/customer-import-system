using CustomerImport.Domain.Entities;

namespace CustomerImport.Application.Dtos;

public record ImportJobDto(
    Guid Id,
    string FileName,
    long FileSize,
    DateTime UploadedAt,
    string Status,
    DateTime? StartedAt,
    DateTime? CompletedAt,
    int TotalRecords,
    int ProcessedRecords,
    int SuccessCount,
    int ErrorCount,
    int DuplicateCount,
    int ProgressPercent,
    double? DurationSeconds,
    string? FailureReason)
{
    public static ImportJobDto From(ImportJob j) => new(
        j.Id, j.FileName, j.FileSize, j.UploadedAt, j.Status.ToString(),
        j.StartedAt, j.CompletedAt, j.TotalRecords, j.ProcessedRecords,
        j.SuccessCount, j.ErrorCount, j.DuplicateCount,
        j.TotalRecords > 0 ? (int)(j.ProcessedRecords * 100L / j.TotalRecords) : 0,
        j.StartedAt.HasValue && j.CompletedAt.HasValue
            ? (j.CompletedAt.Value - j.StartedAt.Value).TotalSeconds
            : null,
        j.FailureReason);
}