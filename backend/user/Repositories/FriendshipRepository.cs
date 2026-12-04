using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using user.Models;
using Shared.Configuration;

namespace user.Repositories;

// Доступ к коллекции friendships: поиск связей, списки друзей и заявок.
public class FriendshipRepository
{
    private readonly IMongoCollection<Friendship> _friendships;

    // Получаем коллекцию friendships из общей базы.
    public FriendshipRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _friendships = database.GetCollection<Friendship>("friendships");
    }

    // Создаёт уникальный индекс по паре участников.
    public static void EnsureIndexes(IMongoDatabase database)
    {
        var friendships = database.GetCollection<Friendship>("friendships");

        // Уникальность не даёт завести две записи для одной и той же пары.
        friendships.Indexes.CreateOne(new CreateIndexModel<Friendship>(
            Builders<Friendship>.IndexKeys.Ascending(f => f.UserA).Ascending(f => f.UserB),
            new CreateIndexOptions { Unique = true, Name = "ux_friendship_pair" }));
    }

    // Ищет связь по id; невалидный ObjectId сразу считаем отсутствующим.
    public async Task<Friendship?> FindByIdAsync(string id)
    {
        if (!ObjectId.TryParse(id, out _)) return null;
        return await _friendships.Find(f => f.Id == id).FirstOrDefaultAsync();
    }

    // Ищет связь между двумя пользователями независимо от порядка id.
    public async Task<Friendship?> FindBetweenAsync(string firstUserId, string secondUserId)
    {
        // Приводим пару к единому порядку, иначе запрос не найдёт запись.
        var (userA, userB) = Friendship.OrderPair(firstUserId, secondUserId);
        return await _friendships.Find(f => f.UserA == userA && f.UserB == userB)
            .FirstOrDefaultAsync();
    }

    // Возвращает id всех принятых друзей пользователя.
    public async Task<List<string>> GetFriendIdsAsync(string userId)
    {
        var friendships = await _friendships
            .Find(f => f.Status == FriendshipStatus.Accepted &&
                       (f.UserA == userId || f.UserB == userId))
            .ToListAsync();

        // Друг — это второй участник пары, то есть «не я».
        return friendships
            .Select(f => f.UserA == userId ? f.UserB : f.UserA)
            .ToList();
    }

    // Входящие непрочитанные/необработанные заявки, новые сверху.
    public async Task<List<Friendship>> GetIncomingPendingAsync(string userId)
        => await _friendships
            .Find(f => f.Status == FriendshipStatus.Pending &&
                       f.RequestedBy != userId &&      // исключаем свои исходящие
                       (f.UserA == userId || f.UserB == userId))
            .SortByDescending(f => f.CreatedAt)
            .ToListAsync();

    // id пользователей, которым текущий отправил заявку и ответа ещё нет.
    public async Task<List<string>> GetOutgoingPendingIdsAsync(string userId)
    {
        var friendships = await _friendships
            .Find(f => f.Status == FriendshipStatus.Pending && f.RequestedBy == userId)
            .ToListAsync();

        return friendships
            .Select(f => f.UserA == userId ? f.UserB : f.UserA)
            .ToList();
    }

    // Создаёт новую запись связи.
    public Task CreateAsync(Friendship friendship)
        => _friendships.InsertOneAsync(friendship);

    // Полностью заменяет документ связи по id.
    public Task UpdateAsync(Friendship friendship)
        => _friendships.ReplaceOneAsync(f => f.Id == friendship.Id, friendship);

    // Удаляет связь между двумя пользователями.
    public async Task DeleteBetweenAsync(string firstUserId, string secondUserId)
    {
        var (userA, userB) = Friendship.OrderPair(firstUserId, secondUserId);
        await _friendships.DeleteOneAsync(f => f.UserA == userA && f.UserB == userB);
    }

    // Считает количество принятых друзей у одного пользователя.
    public Task<long> CountAcceptedAsync(string userId)
        => _friendships.CountDocumentsAsync(
            f => f.Status == FriendshipStatus.Accepted &&
                 (f.UserA == userId || f.UserB == userId));

    // Считает друзей сразу для набора пользователей одним проходом.
    public async Task<Dictionary<string, int>> CountAcceptedForUsersAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();

        // Заранее заполняем нулями, чтобы у пользователей без друзей тоже был результат.
        var counts = ids.ToDictionary(id => id, _ => 0);
        if (ids.Count == 0) return counts;

        // Пользователь может быть как в UserA, так и в UserB,
        // поэтому считаем двумя отдельными агрегациями и складываем.
        var asUserA = await _friendships.Aggregate()
            .Match(f => f.Status == FriendshipStatus.Accepted && ids.Contains(f.UserA))
            .Group(f => f.UserA, group => new { Id = group.Key, Count = group.Count() })
            .ToListAsync();

        var asUserB = await _friendships.Aggregate()
            .Match(f => f.Status == FriendshipStatus.Accepted && ids.Contains(f.UserB))
            .Group(f => f.UserB, group => new { Id = group.Key, Count = group.Count() })
            .ToListAsync();

        foreach (var row in asUserA.Concat(asUserB))
        {
            if (counts.ContainsKey(row.Id))
                counts[row.Id] += row.Count;
        }

        return counts;
    }
}
