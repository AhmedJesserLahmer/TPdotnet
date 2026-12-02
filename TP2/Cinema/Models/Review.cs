using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Cinema.Models;

// Document MongoDB : structure libre (étiquettes optionnelles, etc.), pas de migration
public class Review
{
    [BsonId, BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }
    public int MovieId { get; set; }          // référence logique vers SQL Server (pas de FK)
    public int Rating { get; set; }
    public string Comment { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
