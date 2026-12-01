using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Csv;
using CustomerImport.Application.Validation;
using CustomerImport.Domain.Entities;
using CustomerImport.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace CustomerImport.Application.Services;

public class ImportProcessor : IImportProcessor
{
    private const int ErrorBatchSize = 1000;
    private const int ProgressInterval = 5000;

    private readonly IImportJobRepository _repo;
    private readonly IImportErrorRepository _errorRepo;
    private readonly IFileStorage _storage;
    private readonly CustomerCsvReader _reader;
    private readonly RowValidator _validator;
    private readonly ILogger<ImportProcessor> _logger;

    public ImportProcessor(
        IImportJobRepository repo,
        IImportErrorRepository errorRepo,
        IFileStorage storage,
        CustomerCsvReader reader,
        RowValidator validator,
        ILogger<ImportProcessor> logger)
    {
        _repo = repo;
        _errorRepo = errorRepo;
        _storage = storage;
        _reader = reader;
        _validator = validator;
        _logger = logger;
    }

    public async Task ProcessAsync(Guid jobId, CancellationToken ct)
    {
        var job = await _repo.GetByIdAsync(jobId, ct);
        if (job is null)
        {
            _logger.LogWarning("Job bulunamadı: {JobId}", jobId);
            return;
        }

        job.Status = ImportStatus.Processing;
        job.StartedAt = DateTime.UtcNow;
        job.CompletedAt = null;
        job.FailureReason = null;
        job.ProcessedRecords = job.SuccessCount = job.ErrorCount = job.DuplicateCount = 0;

        await using (var countStream = _storage.OpenRead(job.StoredFilePath))
        {
            job.TotalRecords = await _reader.CountRecordsAsync(countStream, ct);
        }
        await _repo.UpdateAsync(job, ct);

        _logger.LogInformation("Job başladı. JobId={JobId}, Total={Total}", jobId, job.TotalRecords);

        var errors = new List<ImportError>(ErrorBatchSize);

        await using var stream = _storage.OpenRead(job.StoredFilePath);

        await foreach (var row in _reader.ReadAsync(stream, ct))
        {
            job.ProcessedRecords++;

            var result = _validator.Validate(row.Data);
            if (result.IsValid)
            {
                // TODO adım 8: result.Customer batch'e eklenip veritabanına yazılacak
                job.SuccessCount++;
            }
            else
            {
                job.ErrorCount++;
                errors.Add(new ImportError
                {
                    ImportJobId = job.Id,
                    RowNumber = row.RowNumber,
                    ErrorType = ImportErrorType.Validation,
                    ErrorMessage = Truncate(string.Join(" | ", result.Errors), 1000),
                    RawData = Truncate(row.RawData, 1000)
                });
            }

            if (errors.Count >= ErrorBatchSize)
            {
                await _errorRepo.AddRangeAsync(errors, ct);
                errors.Clear();
            }

            if (job.ProcessedRecords % ProgressInterval == 0)
            {
                await _errorRepo.AddRangeAsync(errors, ct);
                errors.Clear();
                await _repo.UpdateAsync(job, ct);
            }
        }

        await _errorRepo.AddRangeAsync(errors, ct);

        job.TotalRecords = job.ProcessedRecords;
        job.CompletedAt = DateTime.UtcNow;
        job.Status = DecideFinalStatus(job);

        if (job.Status == ImportStatus.Failed)
            job.FailureReason = job.ProcessedRecords == 0
                ? "Dosyada hiç kayıt bulunamadı."
                : "Hiçbir kayıt başarıyla işlenemedi.";

        await _repo.UpdateAsync(job, ct);

        _logger.LogInformation(
            "Job bitti. JobId={JobId}, Status={Status}, Processed={P}, Success={S}, Error={E}",
            jobId, job.Status, job.ProcessedRecords, job.SuccessCount, job.ErrorCount);
    }

    private static ImportStatus DecideFinalStatus(ImportJob job)
    {
        if (job.SuccessCount == 0) return ImportStatus.Failed;
        if (job.ErrorCount > 0 || job.DuplicateCount > 0) return ImportStatus.PartiallyCompleted;
        return ImportStatus.Completed;
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..max];
}