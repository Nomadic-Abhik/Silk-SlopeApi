using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace OrderManagement.Models;

public class Order
{
    [BsonId]
    [BsonRepresentation(BsonType.ObjectId)]
    [JsonIgnore]
    public string? Id { get; set; }

    [BsonElement("orderId")]
    [JsonPropertyName("orderId")]
    public long OrderId { get; set; }

    [StringLength(50)]
    [BsonElement("platformOrderId")]
    [JsonPropertyName("platformOrderId")]
    public string PlatformOrderId { get; set; } = string.Empty;

    [Required]
    [StringLength(100)]
    [BsonElement("customerName")]
    [JsonPropertyName("customerName")]
    public string CustomerName { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(20)]
    [BsonElement("phone")]
    [JsonPropertyName("phone")]
    public string Phone { get; set; } = string.Empty;

    [Required]
    [EmailAddress]
    [StringLength(255)]
    [BsonElement("emailId")]
    [JsonPropertyName("emailId")]
    public string EmailId { get; set; } = string.Empty;

    [StringLength(50)]
    [BsonElement("orderStatusId")]
    [JsonPropertyName("orderStatusId")]
    public string OrderStatusId { get; set; } = string.Empty;

    [BsonElement("inventoryDeducted")]
    [BsonIgnoreIfNull]
    [JsonIgnore]
    public bool? InventoryDeducted { get; set; }

    [StringLength(50)]
    [BsonElement("orderSourceId")]
    [JsonPropertyName("orderSourceId")]
    public string OrderSourceId { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [BsonElement("paymentTypeId")]
    [JsonPropertyName("paymentTypeId")]
    public string PaymentTypeId { get; set; } = string.Empty;

    [StringLength(50)]
    [BsonElement("shipmentId")]
    [JsonPropertyName("shipmentId")]
    public string ShipmentId { get; set; } = string.Empty;

    [StringLength(50)]
    [BsonElement("coupon_code")]
    [JsonPropertyName("coupon_code")]
    public string CouponCode { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    [BsonElement("items")]
    [JsonPropertyName("items")]
    public List<OrderItem> Items { get; set; } = [];

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    [BsonElement("totalPrice")]
    [JsonPropertyName("totalPrice")]
    public decimal TotalPrice { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    [BsonElement("tax")]
    [JsonPropertyName("tax")]
    public decimal Tax { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    [BsonElement("total")]
    [JsonPropertyName("total")]
    public decimal Total { get; set; }

    [BsonElement("addedOn")]
    [JsonIgnore]
    public DateTime AddedOn { get; set; }

    [BsonElement("modifiedOn")]
    [JsonIgnore]
    public DateTime ModifiedOn { get; set; }
}

public class OrderItem
{
    [Required]
    [StringLength(100)]
    [BsonElement("productName")]
    [JsonPropertyName("productName")]
    public string ProductName { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [BsonElement("productCode")]
    [JsonPropertyName("productCode")]
    public string ProductCode { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [BsonElement("productHsn")]
    [JsonPropertyName("productHsn")]
    public string ProductHsn { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    [BsonElement("productWeight")]
    [JsonPropertyName("productWeight")]
    public decimal ProductWeight { get; set; }

    [StringLength(100)]
    [BsonElement("batchNumber")]
    [JsonPropertyName("batchNumber")]
    public string BatchNumber { get; set; } = string.Empty;

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    [BsonElement("mrp")]
    [JsonPropertyName("mrp")]
    public decimal Mrp { get; set; }

    [Range(1, int.MaxValue)]
    [BsonElement("quantity")]
    [JsonPropertyName("quantity")]
    public int Quantity { get; set; }

    [Range(typeof(decimal), "0", "100")]
    [BsonElement("discountPercent")]
    [JsonPropertyName("discountPercent")]
    public decimal DiscountPercent { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    [BsonElement("sellingPrice")]
    [JsonPropertyName("sellingPrice")]
    public decimal SellingPrice { get; set; }

    [Range(typeof(decimal), "0", "79228162514264337593543950335")]
    [BsonElement("subTotal")]
    [JsonPropertyName("subTotal")]
    public decimal SubTotal { get; set; }
}

public class EditOrderRequest
{
    [StringLength(50)]
    [JsonPropertyName("platformOrderId")]
    public string PlatformOrderId { get; set; } = string.Empty;

    [Required]
    [Phone]
    [StringLength(20)]
    [JsonPropertyName("phone")]
    public string Phone { get; set; } = string.Empty;

    [StringLength(50)]
    [JsonPropertyName("shipmentId")]
    public string ShipmentId { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    [JsonPropertyName("orderStatusId")]
    public string OrderStatusId { get; set; } = string.Empty;

    [Required]
    [MinLength(1)]
    [JsonPropertyName("items")]
    public List<OrderItem> Items { get; set; } = [];
}

public class OrderGridItem
{
    [BsonElement("orderId")]
    [JsonPropertyName("orderId")]
    public long OrderId { get; set; }

    [BsonElement("platformOrderId")]
    [JsonPropertyName("platformOrderId")]
    public string PlatformOrderId { get; set; } = string.Empty;

    [BsonElement("customerName")]
    [JsonPropertyName("customerName")]
    public string CustomerName { get; set; } = string.Empty;

    [BsonElement("phone")]
    [JsonPropertyName("phone")]
    public string Phone { get; set; } = string.Empty;

    [BsonElement("emailId")]
    [JsonPropertyName("emailId")]
    public string EmailId { get; set; } = string.Empty;

    [BsonElement("orderStatusId")]
    [JsonPropertyName("orderStatusId")]
    public string OrderStatusId { get; set; } = string.Empty;
}

public class PagedOrderGrid
{
    [JsonPropertyName("items")]
    public IReadOnlyList<OrderGridItem> Items { get; init; } = [];

    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("pageSize")]
    public int PageSize { get; init; }

    [JsonPropertyName("totalCount")]
    public long TotalCount { get; init; }

    [JsonPropertyName("totalPages")]
    public long TotalPages => TotalCount / PageSize
        + (TotalCount % PageSize == 0 ? 0 : 1);
}

public class LookupOption
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;

    [JsonPropertyName("weight")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public decimal? Weight { get; set; }

    [JsonPropertyName("categoryName")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? CategoryName { get; set; }
}

public class OrderCreationOptions
{
    [JsonPropertyName("orderStatuses")]
    public List<LookupOption> OrderStatuses { get; set; } = [];

    [JsonPropertyName("orderSources")]
    public List<LookupOption> OrderSources { get; set; } = [];

    [JsonPropertyName("paymentTypes")]
    public List<LookupOption> PaymentTypes { get; set; } = [];

    [JsonPropertyName("productCodes")]
    public List<LookupOption> ProductCodes { get; set; } = [];
}

public class InventoryOption
{
    [JsonPropertyName("batchNumber")]
    public string BatchNumber { get; set; } = string.Empty;

    [JsonPropertyName("mrp")]
    public int Mrp { get; set; }
}
