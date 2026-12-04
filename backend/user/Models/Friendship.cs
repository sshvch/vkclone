using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace user.Models;

// Запись о связи двух пользователей: заявка, дружба или отказ.
public class Friendship
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = ObjectId.GenerateNewId().ToString();

    // Пара участников хранится в отсортированном порядке (см. OrderPair),
    // чтобы одна и та же связь не дублировалась.
    [BsonElement("user_a")]
    public string UserA { get; set; } = string.Empty;

    [BsonElement("user_b")]
    public string UserB { get; set; } = string.Empty;

    // Текущее состояние связи: pending / accepted / declined.
    [BsonElement("status")]
    public string Status { get; set; } = FriendshipStatus.Pending;

    // Кто именно отправил заявку — нужен, чтобы отличить входящую от исходящей.
    [BsonElement("requested_by")]
    public string RequestedBy { get; set; } = string.Empty;

    [BsonElement("is_read")]
    public bool IsRead { get; set; }

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [BsonElement("updated_at")]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;


    /// Пара друзей хранится в одном порядке, чтобы (A, B) и (B, A) были одной записью.
    public static (string UserA, string UserB) OrderPair(string firstUserId, string secondUserId)
        => string.CompareOrdinal(firstUserId, secondUserId) <= 0
            ? (firstUserId, secondUserId)
            : (secondUserId, firstUserId);
}

// Допустимые состояния связи в друзьях.
public static class FriendshipStatus
{
    public const string Pending = "pending";
    public const string Accepted = "accepted";
    public const string Declined = "declined";
}
