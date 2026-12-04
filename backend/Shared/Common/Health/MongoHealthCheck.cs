using Microsoft.Extensions.Diagnostics.HealthChecks;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Shared.Health;

/// <summary>
/// Проверка доступности MongoDB через команду ping.
/// Используется в /health и в healthcheck docker-compose.
/// </summary>
public sealed class MongoHealthCheck(IMongoClient client) : IHealthCheck
{
    // Отправляет команду ping в admin-базу и сообщает результат проверки.
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await client
                .GetDatabase("admin")
                .RunCommandAsync<BsonDocument>(
                    new BsonDocument("ping", 1),
                    cancellationToken: cancellationToken);

            return HealthCheckResult.Healthy("MongoDB доступна");
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("MongoDB недоступна", exception);
        }
    }
}
