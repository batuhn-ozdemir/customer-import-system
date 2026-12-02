using CustomerImport.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace CustomerImport.Api.Middleware;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext context, Exception exception, CancellationToken ct)
    {
        // istemci isteği yarıda kestiyse bu bir hata değil
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            return true;

        var (status, title, detail) = exception switch
        {
            InvalidFileException ex => (StatusCodes.Status400BadRequest, "Geçersiz dosya", ex.Message),
            _ => (StatusCodes.Status500InternalServerError, "Beklenmeyen hata", "Sunucuda bir hata oluştu.")
        };

        if (status >= 500)
            _logger.LogError(exception, "Yakalanmamış hata: {Path}", context.Request.Path);
        else
            _logger.LogWarning("İstek reddedildi: {Path}, {Message}", context.Request.Path, exception.Message);

        context.Response.StatusCode = status;
        await context.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,        // 500'de iç hata detayını istemciye vermiyoruz
            Instance = context.Request.Path
        }, ct);

        return true;
    }
}