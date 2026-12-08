using MongoDB.Bson;
using ProcureManagement.Models;
using ProcureManagement.Repositories;

namespace ProcureManagement.Managers;

public class ProcurementManager : IProcurementManager
{
    private readonly IProcurementRepository _procurementRepository;

    public ProcurementManager(IProcurementRepository procurementRepository)
    {
        _procurementRepository = procurementRepository;
    }

   public Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync()
    {
        return _procurementRepository.GetAllProcurementStatusesAsync();
    }

    public Task<PagedProcurementOrders> GetActiveProcurementRequestsAsync(int page, int pageSize)
    {
        return _procurementRepository.GetActiveProcurementOrderAsync(page, pageSize);
    }

    public Task<PagedProcurementOrders> GetPastProcurementRequestsAsync(int page, int pageSize)
    {
        return _procurementRepository.GetPastProcurementOrderAsync(page, pageSize);
    }

    public Task<BsonDocument> AddProcurementAsync(BsonDocument procurement)
    {
        return _procurementRepository.AddProcurementAsync(procurement);
    }

    public Task<bool> UpdateProcurementByIdAsync(string id, BsonDocument procurement)
    {
        return _procurementRepository.UpdateProcurementByIdAsync(id, procurement);
    }
    
}