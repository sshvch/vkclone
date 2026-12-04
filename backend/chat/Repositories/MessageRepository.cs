using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Chat.Models;
using Shared.Configuration;

namespace Chat.Repositories;

// Репозиторий сообщений: прямая работа с коллекцией Mongo "messages".
public class MessageRepository
{
    private readonly IMongoCollection<ChatMessage> _messages;

    // Получаем коллекцию сообщений из базы, имя которой задано в настройках.
    public MessageRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _messages = database.GetCollection<ChatMessage>("messages");
    }

    // Создаёт два зеркальных индекса (A→B и B→A), чтобы переписка в любом направлении искалась быстро.
    public static void EnsureIndexes(IMongoDatabase database)
    {
        var messages = database.GetCollection<ChatMessage>("messages");

        messages.Indexes.CreateOne(new CreateIndexModel<ChatMessage>(
            Builders<ChatMessage>.IndexKeys
                .Ascending(m => m.FromUserId)
                .Ascending(m => m.ToUserId)
                .Descending(m => m.CreatedAt),
            new CreateIndexOptions { Name = "ix_messages_from_to_created_at" }));

        messages.Indexes.CreateOne(new CreateIndexModel<ChatMessage>(
            Builders<ChatMessage>.IndexKeys
                .Ascending(m => m.ToUserId)
                .Ascending(m => m.FromUserId)
                .Descending(m => m.CreatedAt),
            new CreateIndexOptions { Name = "ix_messages_to_from_created_at" }));
    }

    // Сохраняет новое сообщение.
    public Task AddAsync(ChatMessage message)
        => _messages.InsertOneAsync(message);

    // Возвращает последние сообщения переписки в хронологическом порядке.
    public async Task<List<ChatMessage>> GetConversationAsync(string firstUserId, string secondUserId, int limit)
    {
        // Берём сообщения в обе стороны: от первого второму и наоборот.
        var messages = await _messages
            .Find(m =>
                (m.FromUserId == firstUserId && m.ToUserId == secondUserId) ||
                (m.FromUserId == secondUserId && m.ToUserId == firstUserId))
            // Сначала берём самые новые limit штук, а потом разворачиваем в прямой порядок.
            .SortByDescending(m => m.CreatedAt)
            .Limit(limit)
            .ToListAsync();

        return messages.OrderBy(m => m.CreatedAt).ToList();
    }
}
