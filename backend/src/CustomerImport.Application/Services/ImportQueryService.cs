using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Csv;
using CustomerImport.Application.Dtos;
using CustomerImport.Domain.Enums;

namespace CustomerImport.Application.Services;

public class ImportQueryService
{
    private readonly IImportJobRepository _jobs;
    private readonly IImportErrorRepository _errors;
    private readonly ErrorReportWriter _reportWriter;

    public ImportQueryService(
        IImportJobRepository jobs,
        IImportErrorRepository errors,
        ErrorReportWriter reportWriter)
    {
        _jobs = jobs;
        _errors = errors;
        _reportWriter = reportWriter;
    }

    public async Task<ImportJobDto?> GetAsync(Guid id, CancellationToken ct)
    {
        var job = await _jobs.GetByIdAsync(id, ct);
        return job is null ? null : ImportJobDto.From(job);
    }

    public async Task<PagedResult<ImportJobDto>> ListAsync(int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePaging(page, pageSize);

        var (items, total) = await _jobs.GetPagedAsync(page, pageSize, ct);
        return new PagedResult<ImportJobDto>(
            items.Select(ImportJobDto.From).ToList(), page, pageSize, total);
    }

    public async Task<PagedResult<ImportErrorDto>> GetErrorsAsync(
        Guid jobId, ImportErrorType? type, int page, int pageSize, CancellationToken ct)
    {
        (page, pageSize) = NormalizePaging(page, pageSize);

        var (items, total) = await _errors.GetPagedAsync(jobId, type, page, pageSize, ct);
        return new PagedResult<ImportErrorDto>(
            items.Select(ImportErrorDto.From).ToList(), page, pageSize, total);
    }

    public Task WriteErrorReportAsync(Guid jobId, Stream output, CancellationToken ct)
        => _reportWriter.WriteAsync(output, _errors.StreamByJobAsync(jobId), ct);

    private static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
        => (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
}