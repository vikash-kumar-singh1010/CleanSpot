
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace CleanSpot.Models
{
    public class Report
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string? Id { get; set; }

        [BsonElement("userId")]
        public string UserId { get; set; } = string.Empty;

        [BsonElement("userName")]
        public string UserName { get; set; } = string.Empty;

        [BsonElement("category")]
        public string Category { get; set; } = string.Empty;

        [BsonElement("title")]
        public string Title { get; set; } = string.Empty;

        [BsonElement("description")]
        public string Description { get; set; } = string.Empty;

        [BsonElement("location")]
        public string Location { get; set; } = string.Empty;

        [BsonElement("photoPath")]
        public string? PhotoPath { get; set; }

        [BsonElement("status")]
        public string Status { get; set; } = "Pending";

        [BsonElement("createdAt")]
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        // Authority Assignment
        [BsonElement("assignedDepartment")]
        public string AssignedDepartment { get; set; } = string.Empty;

        [BsonElement("assignedAt")]
        public DateTime? AssignedAt { get; set; }

        [BsonElement("assignedBy")]
        public string AssignedBy { get; set; } = string.Empty;

        // Complete complaint progress history
        [BsonElement("statusHistory")]
        public List<ReportStatusUpdate> StatusHistory { get; set; } = new();
    }

    public class ReportStatusUpdate
    {
        [BsonElement("status")]
        public string Status { get; set; } = string.Empty;

        [BsonElement("updatedAt")]
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        [BsonElement("note")]
        public string Note { get; set; } = string.Empty;
    }
}
