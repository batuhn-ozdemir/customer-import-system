using CustomerImport.Domain.Entities;

namespace CustomerImport.Application.Abstractions;

public interface IImportJobRepository
{
    Task AddAsync(ImportJob job, CancellationToken ct);
    Task<ImportJob?> GetByIdAsync(Guid id, CancellationToken ct);
}