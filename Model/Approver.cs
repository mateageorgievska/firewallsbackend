using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Models
{
    public class Approver
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = default!;

        public string Name { get; set; } = default!;
        public string Email { get; set; } = default!;

        [BsonIgnoreIfNull]
        public string? Project { get; set; } 

        public bool IsActive { get; set; } = true;
    }
}
