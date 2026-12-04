using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Content.Models;

// Модель комментария к посту, хранится в коллекции Mongo "comments".
public class Comment
{
    // Идентификатор документа Mongo, генерируется сразу как ObjectId-строка.
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

 
    // id поста, к которому относится комментарий.
    [BsonElement("post_id")]
    public string PostId { get; set; } = string.Empty;

    // id пользователя, написавшего комментарий.
    [BsonElement("author_id")]
    public string AuthorId { get; set; } = string.Empty;

    // Текст комментария.
    [BsonElement("text")]
    public string Text { get; set; } = string.Empty;

    // Время создания в UTC.
    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
