using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using MongoDB.Driver;
using Shared.Configuration;
using Shared.Health;

namespace Shared.Extensions;

/// <summary>
/// Общая инфраструктура всех сервисов: Mongo, JWT, CORS, Swagger,
/// health checks. Program.cs каждого сервиса остаётся коротким.
/// </summary>
public static class ServiceCollectionExtensions
{
    // Имя CORS-политики, чтобы не писать строку в разных местах.
    public const string CorsPolicy = "AllowReact";

    // Регистрирует настройки Mongo и singleton-клиент базы.
    public static IServiceCollection AddMongoDatabase(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<MongoDbSettings>(configuration.GetSection("MongoDB"));

        // Настройки читаются при первом обращении, а не на старте:
        // так их можно переопределить в интеграционных тестах.
        services.AddSingleton<IMongoClient>(provider =>
        {
            var settings = provider.GetRequiredService<IOptions<MongoDbSettings>>().Value;

            if (string.IsNullOrWhiteSpace(settings.ConnectionString))
                throw new InvalidOperationException("MongoDB:ConnectionString не настроен");

            return new MongoClient(settings.ConnectionString);
        });

        return services;
    }

    // Настраивает JWT-аутентификацию: проверку подписи, срока и издателя.
    public static IServiceCollection AddJwtAuthentication(
        this IServiceCollection services,
        Action<JwtBearerOptions>? configure = null)
    {
        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();

        services
            .AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IConfiguration>((options, configuration) =>
            {
                var key = configuration["Jwt:Key"]
                    ?? throw new InvalidOperationException("Jwt:Key не настроен");

                options.TokenValidationParameters = new TokenValidationParameters
                {
                    // Проверяем все ключевые поля токена, чтобы отсечь подделки.
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = configuration["Jwt:Issuer"],
                    ValidAudience = configuration["Jwt:Audience"],
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key))
                };

                configure?.Invoke(options);
            });

        services.AddAuthorization();
        return services;
    }

    // Разрешает запросы с фронтенда; адреса берутся из конфигурации.
    public static IServiceCollection AddAppCors(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var origins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>();
        // Если список не задан, используем адреса локальной разработки.
        if (origins is null || origins.Length == 0)
        {
            origins =
            [
                "http://localhost:5173",
                "http://127.0.0.1:5173",
                "http://localhost:8080"
            ];
        }

        services.AddCors(options =>
        {
            options.AddPolicy(CorsPolicy, policy =>
                policy.WithOrigins(origins)
                    .AllowAnyHeader()
                    .AllowAnyMethod()
                    .AllowCredentials());
        });

        return services;
    }

    // Настраивает Swagger и кнопку авторизации по Bearer-токену.
    public static IServiceCollection AddSwaggerWithAuth(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "VK Clone API",
                Version = "v1",
                Description = "Учебный аналог VK: авторизация, профили, друзья, лента и чат."
            });

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Вставьте JWT, полученный в /api/auth/login"
            });

            options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", document)] = []
            });
        });

        return services;
    }

    // Добавляет health checks, включая проверку доступности MongoDB.
    public static IServiceCollection AddAppHealthChecks(this IServiceCollection services)
    {
        services
            .AddHealthChecks()
            .AddCheck<MongoHealthCheck>("mongodb", tags: ["ready"]);

        return services;
    }
}
