using CustomerImport.Application.Abstractions;
using CustomerImport.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace CustomerImport.Application.Services;

public class ImportProcessor : IImportProcessor
{
    private readonly IImportJobRepository _repo;
    private readonly ILogger<ImportProcessor> _logger;

    public ImportProcessor(IImportJobRepository repo, ILogger<ImportProcessor> logger)
    {
        _repo = repo;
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
        await _repo.UpdateAsync(job, ct);

        // TODO: adım 7'de gerçek işleme gelecek
        await Task.Delay(TimeSpan.FromSeconds(5), ct);

        job.Status = ImportStatus.Completed;
        job.CompletedAt = DateTime.UtcNow;
        await _repo.UpdateAsync(job, ct);

        _logger.LogInformation("Job tamamlandı: {JobId}", jobId);
    }
}