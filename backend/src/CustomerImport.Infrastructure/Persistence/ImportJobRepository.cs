using CustomerImport.Application.Abstractions;
using CustomerImport.Domain.Entities;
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
}