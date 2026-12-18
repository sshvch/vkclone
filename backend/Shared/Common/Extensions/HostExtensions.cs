using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Serilog;

namespace Shared.Extensions;

// Общие настройки хоста: структурированные логи Serilog.
public static class HostExtensions
{
    /// <summary>
    /// Структурированные логи в консоль (Serilog).
    /// </summary>
    public static IHostBuilder UseAppSerilog(this IHostBuilder host) =>
        host.UseSerilog((context, services, configuration) => configuration
            .ReadFrom.Configuration(context.Configuration)
            .Enrich.FromLogContext()
            .WriteTo.Console());

    // Render задаёт порт через PORT; локально порт берётся из Dockerfile.
    public static WebApplicationBuilder UseConfiguredPort(this WebApplicationBuilder builder)
    {
        var port = Environment.GetEnvironmentVariable("PORT");
        if (!string.IsNullOrWhiteSpace(port))
            builder.WebHost.UseUrls($"http://+:{port}");

        return builder;
    }

    // Включает логирование каждого HTTP-запроса через Serilog.
    public static WebApplication UseAppRequestLogging(this WebApplication app)
    {
        app.UseSerilogRequestLogging();
        return app;
    }
}
