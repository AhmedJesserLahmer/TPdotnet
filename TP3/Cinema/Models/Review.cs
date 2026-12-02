using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Cinema.Models;

// document MongoDB : structure variable, pas de migration
[BsonIgnoreExtraElements]
public class Review
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    public int MovieId { get; set; }          // reference logique vers le catalogue (pas de FK)
    public string Author { get; set; } = "Anonyme";
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;

    [BsonIgnoreIfNull]
    public List<string>? Tags { get; set; }

    [BsonIgnoreIfDefault]
    public bool Spoiler { get; set; }

    [BsonIgnoreIfNull]
    public string? Language { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
