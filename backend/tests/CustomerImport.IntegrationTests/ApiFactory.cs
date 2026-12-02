using CustomerImport.Infrastructure.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CustomerImport.IntegrationTests;

public class ApiFactory : WebApplicationFactory<Program>
{
    private static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
        ?? "Host=localhost;Port=5432;Database=customerimport_test;Username=postgres;Password=postgres";

    private readonly string _uploadPath = Path.Combine(
        Path.GetTempPath(), "customerimport-tests", Guid.NewGuid().ToString("N"));

    public ApiFactory()
    {
        // Worker başlarken tabloları sorgular, o yüzden şema host'tan ÖNCE hazır olmalı
        using var db = CreateDb();
        db.Database.Migrate();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:Default"] = ConnectionString,
                ["Storage:UploadPath"] = _uploadPath,
                ["Import:MaxConcurrentJobs"] = "2"
            });
        });
    }

    public void ResetDatabase()
    {
        using var db = CreateDb();
        db.Database.ExecuteSqlRaw(
            "TRUNCATE TABLE customers, import_errors, import_jobs RESTART IDENTITY");
    }

    private static AppDbContext CreateDb()
        => new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        try
        {
            if (disposing && Directory.Exists(_uploadPath))
                Directory.Delete(_uploadPath, recursive: true);
        }
        catch (IOException)
        {
            // temp klasörü silinemezse testi bozmayalım
        }
    }
}