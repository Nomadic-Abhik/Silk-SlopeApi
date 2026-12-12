namespace InventoryManagement.Models;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;

    public string DatabaseName { get; set; } = string.Empty;

    public string InventoryCollectionName { get; set; } = string.Empty;

    public string ProcurementCollectionName { get; set; } = string.Empty;

    public string ProductMasterCollectionName { get; set; } = string.Empty;
}
