using CustomerImport.Domain.Entities;
using CustomerImport.Domain.Enums;

namespace CustomerImport.Application.Abstractions;

public interface IImportErrorRepository
{
    Task AddRangeAsync(IReadOnlyCollection<ImportError> errors, CancellationToken ct);

    Task<(List<ImportError> Items, int Total)> GetPagedAsync(
        Guid jobId, ImportErrorType? type, int page, int pageSize, CancellationToken ct);

    // export için: hepsini belleğe almadan akıtır
    IAsyncEnumerable<ImportError> StreamByJobAsync(Guid jobId);
}