using MongoDB.Bson;

namespace ProcureManagement.Managers;

public interface IProcurementManager
{
    Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync();

    Task<IReadOnlyList<BsonDocument>> GetActiveProcurementRequestsAsync();

    Task<IReadOnlyList<BsonDocument>> GetPastProcurementRequestsAsync();
}