using MongoDB.Bson;

namespace ProcureManagement.Repositories;

public interface ISupplierMasterRepository
{
    Task<IReadOnlyList<BsonDocument>> GetAllAsync();
}
