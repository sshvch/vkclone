using auth.Models;
using Shared.Configuration;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace auth.Repositories;

public class AuthRepository
{
    private readonly IMongoCollection<User> _users;

    public AuthRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _users = database.GetCollection<User>("users");
    }

    public static void EnsureIndexes(IMongoDatabase database)
    {
        var users = database.GetCollection<User>("users");

        users.Indexes.CreateOne(new CreateIndexModel<User>(
            Builders<User>.IndexKeys.Ascending(u => u.Email),
            new CreateIndexOptions { Name = "ix_users_email" }));
    }

    public async Task<User?> FindByIdAsync(string userId)
    {
        if (!ObjectId.TryParse(userId, out _)) return null;

        return await _users.Find(u => u.Id == userId).FirstOrDefaultAsync();
    }

    public async Task<User?> FindByEmailAsync(string email) =>
        await _users.Find(u => u.Email == email).FirstOrDefaultAsync();

    public Task InsertAsync(User user) =>
        _users.InsertOneAsync(user);

    public Task UpdateAsync(User user) =>
        _users.ReplaceOneAsync(u => u.Id == user.Id, user);
}
