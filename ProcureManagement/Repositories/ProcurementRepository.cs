using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;
using ProcureManagement.Models;

namespace ProcureManagement.Repositories;

public class ProcurementRepository : IProcurementRepository
{
    private readonly IMongoCollection<BsonDocument> _procurementStatuses;

    public ProcurementRepository(IMongoDatabase database, MongoDbSettings settings)
    {
        _procurementStatuses = database.GetCollection<BsonDocument>(
              settings.ProcurementStatusCollectionName);
    }

    public async Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync()
    {
        return await _procurementStatuses
            .Find(Builders<BsonDocument>.Filter.Empty)
            .Sort(Builders<BsonDocument>.Sort.Ascending("status"))
            .ToListAsync();
    }

    public async Task<BsonDocument> GetActiveProcurementOrderAsync()
    {
        throw new NotImplementedException();
    }

    public async Task<BsonDocument> GetPastProcurementOrderAsync()
    {
         throw new NotImplementedException();
    }
}