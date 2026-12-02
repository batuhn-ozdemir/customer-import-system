using CustomerImport.Application.Models;

namespace CustomerImport.Application.Abstractions;

public interface ICustomerBulkWriter
{
    Task<BulkInsertResult> InsertAsync(Guid jobId, IReadOnlyList<ValidRow> rows, CancellationToken ct);
}