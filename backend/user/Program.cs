using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Shared.Configuration;
using Shared.Errors;
using Shared.Extensions;
using user.Filters;
using user.Repositories;
using user.Services;

// Точка входа user-сервиса: регистрация зависимостей,
// настройка middleware и запуск приложения.
var builder = WebApplication.CreateBuilder(args);
builder.UseConfiguredPort();

// Логирование через общий Serilog.
builder.Host.UseAppSerilog();

// Общие сервисы: Mongo, JWT, CORS, Swagger и health-checks.
builder.Services.AddMongoDatabase(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddAppCors(builder.Configuration);
builder.Services.AddSwaggerWithAuth();
builder.Services.AddAppHealthChecks();

// Репозитории, сервисы и фильтр профиля — по одному экземпляру на запрос.
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<FriendshipRepository>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<FriendRequestService>();
builder.Services.AddScoped<EnsureProfileFilter>();

// Подключаем фильтр ко всем контроллерам и общую обработку ошибок.
builder.Services.AddControllers(options =>
    options.Filters.Add<EnsureProfileFilter>());
builder.Services.AddAppExceptionHandling();

var app = builder.Build();

// Обработка ошибок и логирование запросов — первыми в цепочке.
app.UseAppExceptionHandling();
app.UseAppRequestLogging();

// При старте создаём индексы Mongo, чтобы поиск и уникальность работали.
var mongoClient = app.Services.GetRequiredService<MongoDB.Driver.IMongoClient>();
var mongoSettings = app.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
var database = mongoClient.GetDatabase(mongoSettings.DatabaseName);
FriendshipRepository.EnsureIndexes(database);
UserRepository.EnsureIndexes(database);

// Swagger включаем только в режиме разработки.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Папка wwwroot нужна для раздачи аватарок как статики.
var webRoot = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(webRoot);
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(webRoot) });

// CORS, аутентификация по JWT и авторизация.
app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

// Маршруты контроллеров и health-check.
app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// Нужно для интеграционных тестов, чтобы сослаться на сборку.
public partial class Program;
