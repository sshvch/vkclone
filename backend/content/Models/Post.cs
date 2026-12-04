using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Content.Models;

// Модель поста в ленте, хранится в коллекции Mongo "posts".
public class Post
{
    // Идентификатор документа Mongo, генерируется сразу как ObjectId-строка.
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    // id пользователя-автора поста.
    [BsonElement("author_id")]
    public string AuthorId { get; set; } = string.Empty;

    // Текст поста.
    [BsonElement("text")]
    public string Text { get; set; } = string.Empty;

    // Необязательная ссылка на картинку.
    [BsonElement("image_url")]
    public string? ImageUrl { get; set; }

    // Список id пользователей, поставивших лайк (заодно защищает от повторов).
    [BsonElement("likes")]
    public List<string> Likes { get; set; } = new();

    // Кэш количества лайков, чтобы не считать список каждый раз.
    [BsonElement("likes_count")]
    public int LikesCount { get; set; } = 0;

    // Время создания в UTC.
    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
