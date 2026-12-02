using CustomerImport.Application.Abstractions;
using CustomerImport.Infrastructure.Storage;
using CustomerImport.Infrastructure.Persistence;
using CustomerImport.Infrastructure.Queue;
using CustomerImport.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerImport.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<AppDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("Default")));
        services.AddScoped<IImportJobRepository, ImportJobRepository>();
        services.AddSingleton<IFileStorage, LocalFileStorage>();
        services.AddSingleton<IImportQueue, ImportQueue>();
        services.AddHostedService<ImportWorker>();
        services.AddScoped<IImportErrorRepository, ImportErrorRepository>();
        services.AddScoped<ICustomerBulkWriter, CustomerBulkWriter>();

        return services;
    }
}