using CustomerImport.Application.Abstractions;
using CustomerImport.Domain.Entities;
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
}