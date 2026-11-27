using Content.Repositories;
using Content.Services;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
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

builder.Services.AddScoped<PostRepository>();
builder.Services.AddScoped<CommentRepository>();
builder.Services.AddScoped<PostService>();
builder.Services.AddScoped<CommentService>();

builder.Services.AddControllers();
builder.Services.AddAppExceptionHandling();

var app = builder.Build();

app.UseAppExceptionHandling();
app.UseAppRequestLogging();

var mongoClient = app.Services.GetRequiredService<IMongoClient>();
var mongoSettings = app.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
var database = mongoClient.GetDatabase(mongoSettings.DatabaseName);
PostRepository.EnsureIndexes(database);
CommentRepository.EnsureIndexes(database);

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
