using MongoDB.Bson;

namespace ProcureManagement.Repositories;

public interface IProcurementRepository
{
        Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync();

        Task<IReadOnlyList<BsonDocument>> GetActiveProcurementOrderAsync();

        Task<IReadOnlyList<BsonDocument>> GetPastProcurementOrderAsync();
}