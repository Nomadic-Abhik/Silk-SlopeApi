namespace ProcureManagement.Models;

public class MongoDbSettings
{
    public string ConnectionString { get; set; } = string.Empty;

    public string DatabaseName { get; set; } = string.Empty;

    public string ProductMasterCollectionName { get; set; } = string.Empty;

    public string ProcessMasterCollectionName { get; set; } = string.Empty;

    public string CategoryMasterCollectionName { get; set; } = string.Empty;

    public string ManufacturerSupplierMasterCollectionName { get; set; } = string.Empty;

    public string ProcurementStatusCollectionName { get; set; } = string.Empty;

    public string ProcurementMasterCollectionName { get; set; } = string.Empty;
}
