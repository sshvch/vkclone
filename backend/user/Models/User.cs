using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace user.Models;

// Профиль пользователя, как он хранится в коллекции users.
[BsonIgnoreExtraElements]
public class User
{
    // Mongo хранит id как ObjectId, а в коде работаем со строкой.
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string Id { get; set; } = string.Empty;

    [BsonElement("email")]
    public string Email { get; set; } = string.Empty;

    // В базе имя лежит в поле name, а не first_name.
    [BsonElement("name")]
    public string FirstName { get; set; } = string.Empty;

    // Аналогично фамилия хранится в surname.
    [BsonElement("surname")]
    public string LastName { get; set; } = string.Empty;

    [BsonElement("city")]
    public string? City { get; set; }

    [BsonElement("phone")]
    public string? Phone { get; set; }

    [BsonElement("avatar_url")]
    public string? AvatarUrl { get; set; }

    [BsonElement("status")]
    public string? Status { get; set; }

    [BsonElement("created_at")]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Мягкое удаление: такие пользователи не показываются в списках.
    [BsonElement("is_deleted")]
    public bool IsDeleted { get; set; }
}
