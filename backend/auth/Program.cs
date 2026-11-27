using auth.Models;
using auth.Repositories;
using auth.Services;
using Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Shared.Configuration;
using Shared.Errors;
using Shared.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseAppSerilog();

builder.Services.AddMongoDatabase(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddAppCors(builder.Configuration);
builder.Services.AddSwaggerWithAuth();
builder.Services.AddAppHealthChecks();

builder.Services.AddScoped<AuthRepository>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<ServiceToken>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();

builder.Services.AddControllers();
builder.Services.AddAppExceptionHandling();

var app = builder.Build();

app.UseAppExceptionHandling();
app.UseAppRequestLogging();

var mongoClient = app.Services.GetRequiredService<MongoDB.Driver.IMongoClient>();
var mongoSettings = app.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
AuthRepository.EnsureIndexes(mongoClient.GetDatabase(mongoSettings.DatabaseName));

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
