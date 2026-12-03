using MongoDB.Bson;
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

    public Task<IReadOnlyList<BsonDocument>> GetActiveProcurementRequestsAsync()
    {
        return _procurementRepository.GetActiveProcurementOrderAsync();
    }

    public Task<IReadOnlyList<BsonDocument>> GetPastProcurementRequestsAsync()
    {
        return _procurementRepository.GetPastProcurementOrderAsync();
    }
    
}