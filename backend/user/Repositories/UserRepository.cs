using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;
using user.Models;
using Shared.Configuration;
namespace user.Repositories;

// Доступ к коллекции users: поиск, создание и обновление профилей.
public class UserRepository
{

    private readonly IMongoCollection<User> _users;

    // Получаем коллекцию users из общей базы.
    public UserRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _users = database.GetCollection<User>("users");
    }

    // Создаёт индекс по имени и фамилии для сортировки и поиска.
    public static void EnsureIndexes(IMongoDatabase database)
    {
        var users = database.GetCollection<User>("users");

        users.Indexes.CreateOne(new CreateIndexModel<User>(
            Builders<User>.IndexKeys
                .Ascending(u => u.FirstName)
                .Ascending(u => u.LastName),
            new CreateIndexOptions { Name = "ix_users_name" }));
    }

    // Ищет пользователя по id; невалидный ObjectId сразу считаем отсутствующим.
    public async Task<User?> FindUserById(string userId)
    {
        if (!ObjectId.TryParse(userId, out _)) return null;

        var user = await _users.Find(u => u.Id == userId).FirstOrDefaultAsync();
        if (user is null) { return null; }
        return user;
    }

    // Создаёт профиль, только если его ещё нет (upsert по id).
    public async Task CreateIfNotExistsAsync(User user)
    {
        // SetOnInsert задаёт поля только при вставке новой записи,
        // существующий профиль не перезаписывается.
        var update = Builders<User>.Update
            .SetOnInsert(u => u.Email, user.Email)
            .SetOnInsert(u => u.FirstName, user.FirstName)
            .SetOnInsert(u => u.LastName, user.LastName)
            .SetOnInsert(u => u.CreatedAt, user.CreatedAt);

        await _users.UpdateOneAsync(
            u => u.Id == user.Id,
            update,
            new UpdateOptions { IsUpsert = true });
    }

    // Полностью заменяет документ пользователя по id.
    public async Task UpdateAsync(User user) =>
        await _users.ReplaceOneAsync(u => u.Id == user.Id, user);

    // Одна страница пользователей с поиском, сортировкой по имени.
    public async Task<List<User>> GetUsersAsync(
        string excludeUserId,
        int page,
        int pageSize,
        string? search)
    {
        return await _users
            .Find(BuildFilter(excludeUserId, search))
            .SortBy(u => u.FirstName)
            .ThenBy(u => u.LastName)
            // page начинается с 1, поэтому пропускаем (page - 1) страниц.
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();
    }

    // Общее количество пользователей под тот же фильтр (для пагинации).
    public Task<long> CountUsersAsync(string excludeUserId, string? search)
        => _users.CountDocumentsAsync(BuildFilter(excludeUserId, search));

    // Достаёт пользователей по набору id одним запросом.
    public async Task<List<User>> FindByIdsAsync(IEnumerable<string> ids)
    {
        var idList = ids.Distinct().ToList();
        if (idList.Count == 0) return new List<User>();

        return await _users
            .Find(Builders<User>.Filter.In(u => u.Id, idList))
            .ToListAsync();
    }

    // Собирает общий фильтр: без себя и удалённых, с поиском по имени/фамилии.
    private static FilterDefinition<User> BuildFilter(string excludeUserId, string? search)
    {
        var builder = Builders<User>.Filter;

        // Исключаем текущего пользователя и мягко удалённых.
        var filter = builder.Ne(u => u.Id, excludeUserId) & builder.Ne(u => u.IsDeleted, true);

        if (!string.IsNullOrWhiteSpace(search))
        {
            // Regex.Escape защищает от спецсимволов, "i" — поиск без учёта регистра.
            var pattern = new BsonRegularExpression(Regex.Escape(search.Trim()), "i");
            filter &= builder.Or(
                builder.Regex(u => u.FirstName, pattern),
                builder.Regex(u => u.LastName, pattern));
        }

        return filter;
    }
}
