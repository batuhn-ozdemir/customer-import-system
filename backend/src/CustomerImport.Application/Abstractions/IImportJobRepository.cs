using CustomerImport.Domain.Entities;
using CustomerImport.Domain.Enums;

namespace CustomerImport.Application.Abstractions;

public interface IImportJobRepository
{
    Task AddAsync(ImportJob job, CancellationToken ct);
    Task<ImportJob?> GetByIdAsync(Guid id, CancellationToken ct);
    Task UpdateAsync(ImportJob job, CancellationToken ct);
    Task<List<ImportJob>> GetByStatusAsync(ImportStatus status, CancellationToken ct);
    Task<(List<ImportJob> Items, int Total)> GetPagedAsync(int page, int pageSize, CancellationToken ct);
}