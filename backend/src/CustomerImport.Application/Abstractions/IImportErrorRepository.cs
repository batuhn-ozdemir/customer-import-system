using CustomerImport.Domain.Entities;

namespace CustomerImport.Application.Abstractions;

public interface IImportErrorRepository
{
    Task AddRangeAsync(IReadOnlyCollection<ImportError> errors, CancellationToken ct);
}