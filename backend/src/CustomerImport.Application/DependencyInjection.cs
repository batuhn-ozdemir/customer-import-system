using CustomerImport.Application.Abstractions;
using CustomerImport.Application.Csv;
using CustomerImport.Application.Services;
using CustomerImport.Application.Validation;
using Microsoft.Extensions.DependencyInjection;

namespace CustomerImport.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<ImportService>();
        services.AddScoped<IImportProcessor, ImportProcessor>();
        services.AddSingleton<CustomerCsvReader>();
        services.AddSingleton<RowValidator>();
        services.AddScoped<ImportQueryService>();
        services.AddSingleton<ErrorReportWriter>();

        return services;
    }
}