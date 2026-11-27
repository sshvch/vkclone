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

builder.Host.UseAppSerilog();

builder.Services.AddMongoDatabase(builder.Configuration);
builder.Services.AddJwtAuthentication(options =>
{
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

builder.Services.AddScoped<MessageRepository>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddSignalR();

builder.Services.AddControllers();
builder.Services.AddAppExceptionHandling();

var app = builder.Build();

app.UseAppExceptionHandling();
app.UseAppRequestLogging();

var mongoClient = app.Services.GetRequiredService<IMongoClient>();
var mongoSettings = app.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
MessageRepository.EnsureIndexes(mongoClient.GetDatabase(mongoSettings.DatabaseName));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHub<ChatHub>("/hubs/chat");
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
