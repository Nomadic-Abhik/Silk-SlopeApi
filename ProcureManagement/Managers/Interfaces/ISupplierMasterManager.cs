using MongoDB.Bson;

namespace ProcureManagement.Managers;

public interface ISupplierMasterManager
{
    Task<IReadOnlyList<BsonDocument>> GetAllAsync();
}
