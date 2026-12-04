using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Chat.Models;

// Модель сообщения чата, хранится в коллекции Mongo "messages".
public class ChatMessage
{
    // Идентификатор документа Mongo, генерируется сразу как ObjectId-строка.
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    // id отправителя.
    [BsonElement("from_user_id")]
    public string FromUserId { get; set; } = string.Empty;

    // id получателя.
    [BsonElement("to_user_id")]
    public string ToUserId { get; set; } = string.Empty;

    // Текст сообщения.
    [BsonElement("text")]
    public string Text { get; set; } = string.Empty;

    // Время отправки в UTC.
    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
