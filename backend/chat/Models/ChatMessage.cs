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

    // Ключ диалога: id двух участников в отсортированном порядке.
    // Благодаря ему (A, B) и (B, A) дают одно и то же значение.
    [BsonElement("conversation_id")]
    public string ConversationId { get; set; } = string.Empty;

    // Собирает ключ диалога так, чтобы порядок участников не имел значения.
    public static string BuildConversationId(string firstUserId, string secondUserId) =>
        string.CompareOrdinal(firstUserId, secondUserId) < 0
            ? $"{firstUserId}:{secondUserId}"
            : $"{secondUserId}:{firstUserId}";

    // Текст сообщения.
    [BsonElement("text")]
    public string Text { get; set; } = string.Empty;

    // Время отправки в UTC.
    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
