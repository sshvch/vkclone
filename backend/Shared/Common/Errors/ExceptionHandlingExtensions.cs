using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Errors;

public static class ExceptionHandlingExtensions
{
    /// <summary>
    /// Регистрирует глобальный обработчик исключений и единый формат
    /// ошибок валидации модели (ProblemDetails).
    /// </summary>
    public static IServiceCollection AddAppExceptionHandling(this IServiceCollection services)
    {
        services.AddExceptionHandler<AppExceptionHandler>();
        services.AddProblemDetails(options =>
        {
            options.CustomizeProblemDetails = context =>
            {
                var status = context.ProblemDetails.Status
                    ?? context.HttpContext.Response.StatusCode;

                context.ProblemDetails.Title = ProblemTitles.For(status);
                context.ProblemDetails.Instance ??= context.HttpContext.Request.Path;
            };
        });

        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(entry => entry.Value?.Errors.Count > 0)
                    .SelectMany(entry => entry.Value!.Errors)
                    .Select(error => string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "Некорректное значение"
                        : error.ErrorMessage)
                    .Distinct()
                    .ToList();

                var problem = new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Ошибка валидации",
                    Detail = errors.Count > 0
                        ? string.Join("; ", errors)
                        : "Некорректный запрос",
                    Instance = context.HttpContext.Request.Path
                };

                return new BadRequestObjectResult(problem);
            };
        });

        return services;
    }

    public static IApplicationBuilder UseAppExceptionHandling(this IApplicationBuilder app)
    {
        app.UseExceptionHandler();
        // Пустые ответы 4xx/5xx (например, 401 от JWT) тоже отдаём как ProblemDetails.
        app.UseStatusCodePages();
        return app;
    }
}
