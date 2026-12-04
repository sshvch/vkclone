using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Shared.Errors;

/// <summary>
/// Глобальный обработчик доменных исключений: контроллеры и сервисы
/// не занимаются формированием HTTP-ответов с ошибками.
/// </summary>
public sealed class AppExceptionHandler(ILogger<AppExceptionHandler> logger) : IExceptionHandler
{
    // Пробует превратить исключение в ProblemDetails; возвращает true, если обработал.
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not AppException appException)
        {
            // Неожиданную ошибку не маскируем: её обработает стандартный
            // механизм ASP.NET Core (ProblemDetails 500 или страница разработчика).
            return false;
        }

        // Логируем ожидаемую ошибку без стектрейса: это не сбой сервера.
        logger.LogInformation(
            "Запрос {Method} {Path} завершился ошибкой {StatusCode}: {Message}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            appException.StatusCode,
            appException.Message);

        httpContext.Response.StatusCode = appException.StatusCode;
        httpContext.Response.ContentType = "application/problem+json";

        // Формируем ответ в едином формате ProblemDetails.
        await httpContext.Response.WriteAsJsonAsync(new ProblemDetails
        {
            Status = appException.StatusCode,
            Title = ProblemTitles.For(appException.StatusCode),
            Detail = appException.Message,
            Instance = httpContext.Request.Path
        }, cancellationToken);

        return true;
    }
}
