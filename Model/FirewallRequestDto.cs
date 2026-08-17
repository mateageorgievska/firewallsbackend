using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Text.Json.Serialization;
namespace Models
{
    [BsonIgnoreExtraElements]
    public class FirewallRequestDto
    {
        [BsonId]
        [JsonIgnore]
        public ObjectId _id { get; set; }

        [BsonIgnore]
        [JsonPropertyName("id")]
        public string Id => _id.ToString();
        public string? RequestId { get; set; }
        public long? FirewallId { get; set; }
        public string? PublicIp { get; set; } = string.Empty;
        public string? Duration { get; set; } = string.Empty; 
        public DateTime? CreatedAt { get; set; } = DateTime.UtcNow;
        public string? RequestedBy { get; set; } = string.Empty;
        public string? Status { get; set; } = "Approved";
        public string? Port { get; set; }
        public string? LabelSelector { get; set; }
        public string? Project { get; set; }
        public string? InstanceId { get; set; } = string.Empty;
        public bool? IsApproverForCurrentUser { get; set; }

    }
}
