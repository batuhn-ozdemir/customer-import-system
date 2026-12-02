using CustomerImport.Api.Middleware;
using CustomerImport.Application;
using CustomerImport.Infrastructure;
using CustomerImport.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Scalar.AspNetCore;
using Serilog;

// Host kurulurken oluşan hatalar da loglansın diye önce basit bir logger
Log.Logger = new LoggerConfiguration().WriteTo.Console().CreateBootstrapLogger();

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.UseSerilog((ctx, services, cfg) => cfg
        .ReadFrom.Configuration(ctx.Configuration)
        .ReadFrom.Services(services));

    builder.Services.AddControllers();
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
    builder.Services.AddProblemDetails();
    builder.Services.AddOpenApi();

    var app = builder.Build();

    using (var scope = app.Services.CreateScope())
    {
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
    }

    app.UseExceptionHandler();      
    app.UseSerilogRequestLogging();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();               // /openapi/v1.json
        app.MapScalarApiReference();    // /scalar/v1
    }

    app.MapControllers();

    app.Run();
}
catch (Exception ex) when (ex.GetType().Name is not ("HostAbortedException" or "StopTheHostException"))
{
    Log.Fatal(ex, "Uygulama beklenmedik şekilde kapandı.");
}
finally
{
    Log.CloseAndFlush();
}

public partial class Program { }