using MongoDB.Bson;

namespace ProcureManagement.Repositories;

public interface IProcurementRepository
{
        Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync();

        Task<BsonDocument> GetActiveProcurementOrderAsync();

        Task<BsonDocument> GetPastProcurementOrderAsync();
}