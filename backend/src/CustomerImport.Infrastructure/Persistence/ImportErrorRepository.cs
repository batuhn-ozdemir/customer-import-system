using CustomerImport.Application.Abstractions;
using CustomerImport.Domain.Entities;
using CustomerImport.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CustomerImport.Infrastructure.Persistence;

public class ImportErrorRepository : IImportErrorRepository
{
    private readonly AppDbContext _db;

    public ImportErrorRepository(AppDbContext db) => _db = db;

    public async Task AddRangeAsync(IReadOnlyCollection<ImportError> errors, CancellationToken ct)
    {
        if (errors.Count == 0) return;

        _db.ImportErrors.AddRange(errors);
        await _db.SaveChangesAsync(ct);

        // Kaydedilenleri change tracker'dan çıkar, yoksa 1M satırlık dosyada bellek şişer
        foreach (var e in errors)
            _db.Entry(e).State = EntityState.Detached;
    }

    public async Task<(List<ImportError> Items, int Total)> GetPagedAsync(
    Guid jobId, ImportErrorType? type, int page, int pageSize, CancellationToken ct)
    {
        var query = _db.ImportErrors.AsNoTracking().Where(x => x.ImportJobId == jobId);

        if (type.HasValue)
            query = query.Where(x => x.ErrorType == type.Value);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(x => x.RowNumber).ThenBy(x => x.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public IAsyncEnumerable<ImportError> StreamByJobAsync(Guid jobId)
        => _db.ImportErrors.AsNoTracking()
            .Where(x => x.ImportJobId == jobId)
            .OrderBy(x => x.RowNumber).ThenBy(x => x.Id)
            .AsAsyncEnumerable();
}