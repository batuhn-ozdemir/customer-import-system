using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerImport.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ImportService>();
        services.AddScoped<IImportProcessor, ImportProcessor>();
        return services;
    }
}