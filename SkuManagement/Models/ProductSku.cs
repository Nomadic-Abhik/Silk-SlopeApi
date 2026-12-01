using System.ComponentModel.DataAnnotations;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace SkuManagement.Models;

public class ProductSku
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    public string? Id { get; set; }

    [Required]
    [RegularExpression("^[a-zA-Z0-9]+$")]
    public string ProductCode { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string ProductName { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ProductShortDescription { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    public string ProductDetailDescription { get; set; } = string.Empty;

    [Required]
    [StringLength(10)]
    public string ProductImage { get; set; } = string.Empty;

    [EnumDataType(typeof(ProductStatus))]
    public ProductStatus Status { get; set; } = ProductStatus.Active;

    public string? AddedBy { get; set; }

    public DateTime AddedOn { get; set; }

    public string? ModifiedBy { get; set; }

    public DateTime ModifiedOn { get; set; }
}
