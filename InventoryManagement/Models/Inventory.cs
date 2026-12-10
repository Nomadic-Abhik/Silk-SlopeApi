using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace InventoryManagement.Models;

public class Inventory
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [Required]
    [StringLength(50)]
    public string ProductCode { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    public int InventoryRef { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    public decimal Mrp { get; set; }

    [Required]
    [StringLength(100)]
    public string BatchNumber { get; set; } = string.Empty;

    [Range(0, int.MaxValue)]
    [BsonIgnore]
    [JsonPropertyName("currentlyProcessing")]
    public int CurrentlyProcessing { get; set; }

    [BsonElement("currentStock")]
    [Range(0, int.MaxValue)]
    public int CurrentStock { get; set; }

    [Range(0, int.MaxValue)]
    [BsonIgnore]
    public int Remaining { get; set; }

    public DateTime AddedOn { get; set; }

    [BsonIgnoreIfDefault]
    public DateTime ModifiedOn { get; set; }
}
