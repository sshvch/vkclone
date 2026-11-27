using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Options;
using Shared.Configuration;
using Shared.Errors;
using Shared.Extensions;
using user.Filters;
using user.Repositories;
using user.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseAppSerilog();

builder.Services.AddMongoDatabase(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddAppCors(builder.Configuration);
builder.Services.AddSwaggerWithAuth();
builder.Services.AddAppHealthChecks();

builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<FriendshipRepository>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<FriendRequestService>();
builder.Services.AddScoped<EnsureProfileFilter>();

builder.Services.AddControllers(options =>
    options.Filters.Add<EnsureProfileFilter>());
builder.Services.AddAppExceptionHandling();

var app = builder.Build();

app.UseAppExceptionHandling();
app.UseAppRequestLogging();

var mongoClient = app.Services.GetRequiredService<MongoDB.Driver.IMongoClient>();
var mongoSettings = app.Services.GetRequiredService<IOptions<MongoDbSettings>>().Value;
var database = mongoClient.GetDatabase(mongoSettings.DatabaseName);
FriendshipRepository.EnsureIndexes(database);
UserRepository.EnsureIndexes(database);

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

var webRoot = Path.Combine(app.Environment.ContentRootPath, "wwwroot");
Directory.CreateDirectory(webRoot);
app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(webRoot) });

app.UseCors(ServiceCollectionExtensions.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

public partial class Program;
