using Microsoft.Extensions.Options;
using MongoDB.Driver;
using Chat.Models;
using Shared.Configuration;

namespace Chat.Repositories;

public class MessageRepository
{
    private readonly IMongoCollection<ChatMessage> _messages;

    public MessageRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _messages = database.GetCollection<ChatMessage>("messages");
    }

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

    public Task AddAsync(ChatMessage message)
        => _messages.InsertOneAsync(message);

    public async Task<List<ChatMessage>> GetConversationAsync(string firstUserId, string secondUserId, int limit)
    {
        var messages = await _messages
            .Find(m =>
                (m.FromUserId == firstUserId && m.ToUserId == secondUserId) ||
                (m.FromUserId == secondUserId && m.ToUserId == firstUserId))
            .SortByDescending(m => m.CreatedAt)
            .Limit(limit)
            .ToListAsync();

        return messages.OrderBy(m => m.CreatedAt).ToList();
    }
}
