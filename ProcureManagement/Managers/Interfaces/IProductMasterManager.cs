using MongoDB.Bson;

namespace ProcureManagement.Managers;

public interface IProductMasterManager
{
    Task<IReadOnlyList<BsonDocument>> GetAllProductByCodeAsync(string productCode);

    Task<IReadOnlyList<BsonDocument>> GetAllProductCodesAndNamesAsync();

    Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync();
}
