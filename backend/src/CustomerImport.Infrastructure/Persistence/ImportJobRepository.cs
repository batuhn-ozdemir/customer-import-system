using CustomerImport.Application.Abstractions;
using CustomerImport.Domain.Entities;
using CustomerImport.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CustomerImport.Infrastructure.Persistence;

public class ImportJobRepository : IImportJobRepository
{
    private readonly AppDbContext _db;

    public ImportJobRepository(AppDbContext db) => _db = db;

    public async Task AddAsync(ImportJob job, CancellationToken ct)
    {
        _db.ImportJobs.Add(job);
        await _db.SaveChangesAsync(ct);
    }

    public Task<ImportJob?> GetByIdAsync(Guid id, CancellationToken ct)
        => _db.ImportJobs.FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task UpdateAsync(ImportJob job, CancellationToken ct)
    {
        _db.ImportJobs.Update(job);
        await _db.SaveChangesAsync(ct);
    }

    public Task<List<ImportJob>> GetByStatusAsync(ImportStatus status, CancellationToken ct)
        => _db.ImportJobs.Where(x => x.Status == status).ToListAsync(ct);

    public async Task<(List<ImportJob> Items, int Total)> GetPagedAsync(
    int page, int pageSize, CancellationToken ct)
    {
        var query = _db.ImportJobs.AsNoTracking();

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.UploadedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }
}