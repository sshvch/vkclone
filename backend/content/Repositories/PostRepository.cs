using Content.Models;
using Shared.Configuration;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Content.Repositories;

public class PostRepository
{
    private readonly IMongoCollection<Post> _posts;

    public PostRepository(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        var database = client.GetDatabase(settings.Value.DatabaseName);
        _posts = database.GetCollection<Post>("posts");
    }

    public static void EnsureIndexes(IMongoDatabase database)
    {
        var posts = database.GetCollection<Post>("posts");

        posts.Indexes.CreateOne(new CreateIndexModel<Post>(
            Builders<Post>.IndexKeys.Descending(p => p.CreatedAt),
            new CreateIndexOptions { Name = "ix_posts_created_at" }));

        posts.Indexes.CreateOne(new CreateIndexModel<Post>(
            Builders<Post>.IndexKeys
                .Ascending(p => p.AuthorId)
                .Descending(p => p.CreatedAt),
            new CreateIndexOptions { Name = "ix_posts_author_created_at" }));
    }

    public async Task InsertAsync(Post post) =>
        await _posts.InsertOneAsync(post);

    public async Task<List<Post>> GetFeedAsync(int page, int pageSize) =>
        await _posts.Find(_ => true)
            .SortByDescending(p => p.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();

    public Task<long> CountAsync() =>
        _posts.CountDocumentsAsync(_ => true);

    public async Task<Post?> FindByIdAsync(string postId)
    {
        if (!ObjectId.TryParse(postId, out _)) return null;
        return await _posts.Find(p => p.Id == postId).FirstOrDefaultAsync();
    }

    public async Task DeleteAsync(string postId)
    {
        if (!ObjectId.TryParse(postId, out _)) return;
        await _posts.DeleteOneAsync(p => p.Id == postId);
    }

    public Task ReplaceAsync(Post post) =>
        _posts.ReplaceOneAsync(p => p.Id == post.Id, post);
}
