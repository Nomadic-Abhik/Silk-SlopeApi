namespace OrderManagement.Models;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;

    public string DatabaseName { get; set; } = string.Empty;

    public string OrderCollectionName { get; set; } = string.Empty;

    public string OrderSequenceCollectionName { get; set; } = string.Empty;

    public string OrderStatusCollectionName { get; set; } = string.Empty;

    public string OrderSourceCollectionName { get; set; } = string.Empty;

    public string OrderPaymentCollectionName { get; set; } = string.Empty;

    public string ProductMasterCollectionName { get; set; } = string.Empty;

    public string CategoryMasterCollectionName { get; set; } = string.Empty;

    public string InventoryCollectionName { get; set; } = string.Empty;

    public string CouponMasterCollectionName { get; set; } = string.Empty;
}
