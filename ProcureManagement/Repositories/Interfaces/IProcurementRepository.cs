using MongoDB.Bson;
using ProcureManagement.Models;

namespace ProcureManagement.Repositories;

public interface IProcurementRepository
{
        Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync();

        Task<PagedProcurementOrders> GetActiveProcurementOrderAsync(int page, int pageSize);

        Task<PagedProcurementOrders> GetPastProcurementOrderAsync(int page, int pageSize);

        Task<BsonDocument> AddProcurementAsync(BsonDocument procurement);

        Task<bool> UpdateProcurementByIdAsync(string id, BsonDocument procurement);
}