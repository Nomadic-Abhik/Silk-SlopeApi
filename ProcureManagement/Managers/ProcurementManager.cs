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

    public async Task<IReadOnlyList<BsonDocument>> GetActiveProcurementRequestsAsync()
    {
        var order = await _procurementRepository.GetActiveProcurementOrderAsync();
        return order is null ? Array.Empty<BsonDocument>() : new[] { order };
    }

    public async Task<IReadOnlyList<BsonDocument>> GetPastProcurementRequestsAsync()
    {
        var order = await _procurementRepository.GetPastProcurementOrderAsync();
        return order is null ? Array.Empty<BsonDocument>() : new[] { order };
    }
    
}