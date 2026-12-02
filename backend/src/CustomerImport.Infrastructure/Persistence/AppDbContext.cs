using CustomerImport.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CustomerImport.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ImportJob> ImportJobs => Set<ImportJob>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<ImportError> ImportErrors => Set<ImportError>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ImportJob>(e =>
        {
            e.ToTable("import_jobs");
            e.HasKey(x => x.Id);
            e.Property(x => x.FileName).HasMaxLength(260).IsRequired();
            e.Property(x => x.StoredFilePath).HasMaxLength(500).IsRequired();
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(30);
            e.HasIndex(x => x.UploadedAt);
        });

        modelBuilder.Entity<Customer>(e =>
        {
            e.ToTable("customers");
            e.HasKey(x => x.Id);
            e.Property(x => x.CustomerNumber).HasMaxLength(50).IsRequired();
            e.Property(x => x.FirstName).HasMaxLength(100).IsRequired();
            e.Property(x => x.LastName).HasMaxLength(100).IsRequired();
            e.Property(x => x.NationalId).HasMaxLength(11).IsRequired();
            e.Property(x => x.Email).HasMaxLength(200).IsRequired();
            e.Property(x => x.Phone).HasMaxLength(30).IsRequired();

            // birden fazla yapma kontrolü bu indexle yapılır
            e.HasIndex(x => x.NationalId).IsUnique();
        });

        modelBuilder.Entity<ImportError>(e =>
        {
            e.ToTable("import_errors");
            e.HasKey(x => x.Id);
            e.Property(x => x.ErrorType).HasConversion<string>().HasMaxLength(20);
            e.Property(x => x.ErrorMessage).HasMaxLength(1000).IsRequired();
            e.HasIndex(x => new { x.ImportJobId, x.RowNumber });

            e.HasOne(x => x.ImportJob)
             .WithMany(j => j.Errors)
             .HasForeignKey(x => x.ImportJobId)
             .OnDelete(DeleteBehavior.Cascade);
        });
    }
}