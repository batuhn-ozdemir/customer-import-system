using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Dtos;
using CustomerImport.Application.Exceptions;
using CustomerImport.Domain.Entities;
using CustomerImport.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Collections;

namespace CustomerImport.Application.Services;

public class ImportService
{
    public const long MaxFileSizeBytes = 200L * 1024 * 1024; // 200 MB

    private readonly IFileStorage _storage;
    private readonly IImportJobRepository _repo;
    private readonly IImportQueue _queue;
    private readonly ILogger<ImportService> _logger;

    public ImportService(
        IFileStorage storage,
        IImportJobRepository repo,
        IImportQueue queue,
        ILogger<ImportService> logger)
    {
        _storage = storage;
        _repo = repo;
        _queue = queue;
        _logger = logger;
    }

    public async Task<ImportJobDto> UploadAsync(
        string fileName, long length, Stream content, CancellationToken ct)
    {
        if (length <= 0)
            throw new InvalidFileException("Dosya boş.");

        if (length > MaxFileSizeBytes)
            throw new InvalidFileException("Dosya boyutu 200 MB sınırını aşıyor.");

        if (!Path.GetExtension(fileName).Equals(".csv", StringComparison.OrdinalIgnoreCase))
            throw new InvalidFileException("Sadece .csv dosyaları yüklenebilir.");

        var jobId = Guid.NewGuid();
        var path = await _storage.SaveAsync(jobId, content, ct);

        var job = new ImportJob
        {
            Id = jobId,
            FileName = Path.GetFileName(fileName),
            StoredFilePath = path,
            FileSize = length,
            UploadedAt = DateTime.UtcNow,
            Status = ImportStatus.Pending
        };

        await _repo.AddAsync(job, ct);
        await _queue.EnqueueAsync(job.Id, ct);

        _logger.LogInformation("Dosya yüklendi. JobId={JobId}, File={File}, Size={Size}",
            job.Id, job.FileName, job.FileSize);

        return ImportJobDto.From(job);
    }
}