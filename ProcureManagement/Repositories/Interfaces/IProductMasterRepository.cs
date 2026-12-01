using MongoDB.Bson;

namespace ProcureManagement.Repositories;

public interface IProductMasterRepository
{
    Task<IReadOnlyList<BsonDocument>> GetAllProductByCodeAsync(string productCode);

    Task<IReadOnlyList<BsonDocument>> GetAllProductCodesAndNamesAsync();

    Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync();
}
