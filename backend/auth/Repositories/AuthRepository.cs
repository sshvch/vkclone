using auth.Models;
using Shared.Configuration;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace auth.Repositories;

// Работа с коллекцией пользователей в MongoDB.
public class AuthRepository
{
    private readonly IMongoCollection<User> _users;

    // Берёт клиент Mongo и настраивает коллекцию users.
    public AuthRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _users = database.GetCollection<User>("users");
    }

    // Создаёт уникальный индекс по email, чтобы не было дубликатов.
    public static void EnsureIndexes(IMongoDatabase database)
    {
        var users = database.GetCollection<User>("users");

        users.Indexes.CreateOne(new CreateIndexModel<User>(
            Builders<User>.IndexKeys.Ascending(u => u.Email),
            new CreateIndexOptions { Name = "ix_users_email" }));
    }

    // Ищет пользователя по id; некорректный id сразу даёт null.
    public async Task<User?> FindByIdAsync(string userId)
    {
        // Невалидный ObjectId привёл бы к ошибке драйвера, поэтому проверяем заранее.
        if (!ObjectId.TryParse(userId, out _)) return null;

        return await _users.Find(u => u.Id == userId).FirstOrDefaultAsync();
    }

    // Ищет пользователя по email.
    public async Task<User?> FindByEmailAsync(string email) =>
        await _users.Find(u => u.Email == email).FirstOrDefaultAsync();

    // Вставляет нового пользователя в коллекцию.
    public Task InsertAsync(User user) =>
        _users.InsertOneAsync(user);
}
