using auth.Models;
using auth.Repositories;
using auth.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Shared.Configuration;
using Shared.Errors;
using Shared.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.UseConfiguredPort();

// Структурированные логи Serilog.
builder.Host.UseAppSerilog();

// Общая инфраструктура из Shared: Mongo, JWT, CORS, Swagger, health checks.
builder.Services.AddMongoDatabase(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddAppCors(builder.Configuration);
builder.Services.AddSwaggerWithAuth();
builder.Services.AddAppHealthChecks();

// Сервисы авторизации и хеширования паролей.
builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ServiceToken>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

// Контроллеры и глобальная обработка ошибок.
builder.Services.AddControllers();
builder.Services.AddAppExceptionHandling();

var app = builder.Build();

// Обработка ошибок должна стоять раньше остальных middleware.
app.UseAppExceptionHandling();
app.UseAppRequestLogging();

// Индексы в Mongo создаём при старте, чтобы не дублировать email.
var mongoClient = app.Services.GetRequiredService<MongoDB.Driver.IMongoClient>();
var mongoSettings = app.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
AuthRepository.EnsureIndexes(mongoClient.GetDatabase(mongoSettings.DatabaseName));

// Swagger доступен только в режиме разработки.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS должен идти до аутентификации, чтобы браузер получал нужные заголовки.
app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Нужно для интеграционных тестов (WebApplicationFactory).
public partial class Program;
