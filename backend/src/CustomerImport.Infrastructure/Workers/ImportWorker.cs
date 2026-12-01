using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Exceptions;
using CustomerImport.Domain.Enums;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CustomerImport.Infrastructure.Workers;

public class ImportWorker : BackgroundService
{
    private readonly IImportQueue _queue;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ImportWorker> _logger;
    private readonly int _concurrency;

    public ImportWorker(
        IImportQueue queue,
        IServiceScopeFactory scopeFactory,
        IConfiguration config,
        ILogger<ImportWorker> logger)
    {
        _queue = queue;
        _scopeFactory = scopeFactory;
        _logger = logger;
        _concurrency = config.GetValue("Import:MaxConcurrentJobs", 2);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ImportWorker başladı. Paralel işlem sayısı: {N}", _concurrency);

        await RecoverJobsAsync(stoppingToken);

        var consumers = Enumerable.Range(0, _concurrency)
            .Select(i => ConsumeAsync(i, stoppingToken));

        await Task.WhenAll(consumers);
    }

    private async Task ConsumeAsync(int consumerNo, CancellationToken ct)
    {
        try
        {
            await foreach (var jobId in _queue.DequeueAllAsync(ct))
            {
                _logger.LogInformation("Consumer {No} job aldı: {JobId}", consumerNo, jobId);
                await RunJobAsync(jobId, ct);
            }
        }
        catch (OperationCanceledException)
        {
            // uygulama kapanıyor
        }
    }

    private async Task RunJobAsync(Guid jobId, CancellationToken ct)
    {
        // her job için ayrı scope -> ayrı DbContext (DbContext thread-safe değil)
        using var scope = _scopeFactory.CreateScope();

        try
        {
            var processor = scope.ServiceProvider.GetRequiredService<IImportProcessor>();
            await processor.ProcessAsync(jobId, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (InvalidFileException ex)
        {
            _logger.LogWarning("Job geçersiz dosya yüzünden başarısız: {JobId}, {Reason}", jobId, ex.Message);
            await MarkFailedAsync(scope, jobId, ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Job işlenirken hata oluştu: {JobId}", jobId);
            await MarkFailedAsync(scope, jobId, ex.Message);
        }
    }

    private static async Task MarkFailedAsync(IServiceScope scope, Guid jobId, string reason)
    {
        var repo = scope.ServiceProvider.GetRequiredService<IImportJobRepository>();
        var job = await repo.GetByIdAsync(jobId, CancellationToken.None);
        if (job is null) return;

        job.Status = ImportStatus.Failed;
        job.FailureReason = reason.Length > 1000 ? reason[..1000] : reason;
        job.CompletedAt = DateTime.UtcNow;
        await repo.UpdateAsync(job, CancellationToken.None);
    }

    // Servis kapanıp açılırsa kuyruk (bellekte) kaybolur. Bunu toparlıyoruz:
    // Pending olanları tekrar kuyruğa at, Processing'de kalanları Failed yap.
    private async Task RecoverJobsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var repo = scope.ServiceProvider.GetRequiredService<IImportJobRepository>();

        var stuck = await repo.GetByStatusAsync(ImportStatus.Processing, ct);
        foreach (var job in stuck)
        {
            job.Status = ImportStatus.Failed;
            job.FailureReason = "Servis yeniden başladığı için işlem yarıda kaldı.";
            job.CompletedAt = DateTime.UtcNow;
            await repo.UpdateAsync(job, ct);
        }

        var pending = await repo.GetByStatusAsync(ImportStatus.Pending, ct);
        foreach (var job in pending)
            await _queue.EnqueueAsync(job.Id, ct);

        if (stuck.Count > 0 || pending.Count > 0)
            _logger.LogWarning("Recovery: {Stuck} yarım job Failed yapıldı, {Pending} job tekrar kuyruğa alındı.",
                stuck.Count, pending.Count);
    }
}