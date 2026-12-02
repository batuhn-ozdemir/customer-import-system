using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Dtos;

namespace CustomerImport.Application.Services;

public class ImportQueryService
{
    private readonly IImportJobRepository _jobs;

    public ImportQueryService(IImportJobRepository jobs)
    {
        _jobs = jobs;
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

    public static (int Page, int PageSize) NormalizePaging(int page, int pageSize)
        => (Math.Max(page, 1), Math.Clamp(pageSize, 1, 100));
}