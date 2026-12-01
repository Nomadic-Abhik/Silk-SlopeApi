using MongoDB.Bson;
using MongoDB.Driver;
using ProcureManagement.Models;

namespace ProcureManagement.Repositories;

public class SupplierMasterRepository : ISupplierMasterRepository
{
    private readonly IMongoCollection<BsonDocument> _supplierMaster;

    public SupplierMasterRepository(IMongoDatabase database, MongoDbSettings settings)
    {
        _supplierMaster = database.GetCollection<BsonDocument>(
            settings.ManufacturerSupplierMasterCollectionName);
    }

    public async Task<IReadOnlyList<BsonDocument>> GetAllAsync()
    {
        return await _supplierMaster.Find(Builders<BsonDocument>.Filter.Empty).ToListAsync();
    }
}
