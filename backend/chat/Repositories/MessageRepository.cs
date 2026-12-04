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

    // Один индекс по ключу диалога и времени: переписка ищется в обе стороны сразу.
    public static void EnsureIndexes(IMongoDatabase database)
    {
        var messages = database.GetCollection<ChatMessage>("messages");

        messages.Indexes.CreateOne(new CreateIndexModel<ChatMessage>(
            Builders<ChatMessage>.IndexKeys
                .Ascending(m => m.ConversationId)
                .Descending(m => m.CreatedAt),
            new CreateIndexOptions { Name = "ix_messages_conversation_created_at" }));
    }

    // Сохраняет новое сообщение.
    public Task AddAsync(ChatMessage message)
        => _messages.InsertOneAsync(message);

    // Возвращает последние сообщения диалога в хронологическом порядке.
    public async Task<List<ChatMessage>> GetConversationAsync(string conversationId, int limit)
    {
        // Все сообщения диалога уже помечены общим ключом.
        var messages = await _messages
            .Find(m => m.ConversationId == conversationId)
            // Сначала берём самые новые limit штук, а потом разворачиваем в прямой порядок.
            .SortByDescending(m => m.CreatedAt)
            .Limit(limit)
            .ToListAsync();

        return messages.OrderBy(m => m.CreatedAt).ToList();
    }
}
