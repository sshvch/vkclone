// Точка входа сервиса контента (посты и комментарии).
using Content.Repositories;
using Content.Services;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Shared.Configuration;
using Shared.Errors;
using Shared.Extensions;

var builder = WebApplication.CreateBuilder(args);
builder.UseConfiguredPort();

// Подключаем общий логгер Serilog.
builder.Host.UseAppSerilog();

// Общие настройки: Mongo, JWT, CORS, Swagger и health-checks.
builder.Services.AddMongoDatabase(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddAppCors(builder.Configuration);
builder.Services.AddSwaggerWithAuth();
builder.Services.AddAppHealthChecks();

// Регистрируем репозитории и сервисы контента (по одному экземпляру на запрос).
builder.Services.AddScoped<PostRepository>();
builder.Services.AddScoped<CommentRepository>();
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<CommentService>();

// Контроллеры и общий обработчик исключений.
builder.Services.AddControllers();
builder.Services.AddAppExceptionHandling();

var app = builder.Build();

// Глобальные middleware для ошибок и логов запросов.
app.UseAppExceptionHandling();
app.UseAppRequestLogging();

// На старте создаём индексы Mongo, чтобы лента и комментарии работали быстро.
var mongoClient = app.Services.GetRequiredService<IMongoClient>();
var mongoSettings = app.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
var database = mongoClient.GetDatabase(mongoSettings.DatabaseName);
PostRepository.EnsureIndexes(database);
CommentRepository.EnsureIndexes(database);

// Swagger включаем только в режиме разработки.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS, аутентификация и авторизация по JWT.
app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Нужен для интеграционных тестов, чтобы ссылаться на сборку Program.
public partial class Program;
