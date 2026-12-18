// Точка входа сервиса чата.
using Chat.Hubs;
using Chat.Repositories;
using Chat.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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
builder.Services.AddJwtAuthentication(options =>
{
    // SignalR не может передать заголовок Authorization из браузера,
    // поэтому для хаба токен принимаем из query-параметра access_token.
    options.Events = new JwtBearerEvents
    {
        OnMessageReceived = context =>
        {
            var accessToken = context.Request.Query["access_token"];
            var path = context.HttpContext.Request.Path;

            if (!string.IsNullOrEmpty(accessToken) &&
                path.StartsWithSegments("/hubs/chat"))
            {
                context.Token = accessToken;
            }

            return Task.CompletedTask;
        }
    };
});
builder.Services.AddAppCors(builder.Configuration);
builder.Services.AddSwaggerWithAuth();
builder.Services.AddAppHealthChecks();

// Репозиторий, сервис чата и SignalR.
builder.Services.AddScoped<MessageRepository>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddSignalR();

// Контроллеры и общий обработчик исключений.
builder.Services.AddControllers();
builder.Services.AddAppExceptionHandling();

var app = builder.Build();

// Глобальные middleware для ошибок и логов запросов.
app.UseAppExceptionHandling();
app.UseAppRequestLogging();

// На старте создаём индексы Mongo для быстрой выборки переписки.
var mongoClient = app.Services.GetRequiredService<IMongoClient>();
var mongoSettings = app.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
MessageRepository.EnsureIndexes(mongoClient.GetDatabase(mongoSettings.DatabaseName));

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
// Регистрируем SignalR-хаб чата по адресу /hubs/chat.
app.MapHub<ChatHub>("/hubs/chat");
app.MapHealthChecks("/health");

app.Run();

// Нужен для интеграционных тестов, чтобы ссылаться на сборку Program.
public partial class Program;
