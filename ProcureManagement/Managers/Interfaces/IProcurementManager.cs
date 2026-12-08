using MongoDB.Bson;
using ProcureManagement.Models;

namespace ProcureManagement.Managers;

public interface IProcurementManager
{
    Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync();

    Task<PagedProcurementOrders> GetActiveProcurementRequestsAsync(int page, int pageSize);

    Task<PagedProcurementOrders> GetPastProcurementRequestsAsync(int page, int pageSize);

    Task<BsonDocument> AddProcurementAsync(BsonDocument procurement);

    Task<bool> UpdateProcurementByIdAsync(string id, BsonDocument procurement);
}