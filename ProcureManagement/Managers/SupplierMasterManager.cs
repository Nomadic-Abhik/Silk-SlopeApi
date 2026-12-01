using MongoDB.Bson;
using ProcureManagement.Repositories;

namespace ProcureManagement.Managers;

public class SupplierMasterManager : ISupplierMasterManager
{
    private readonly ISupplierMasterRepository _supplierMasterRepository;

    public SupplierMasterManager(ISupplierMasterRepository supplierMasterRepository)
    {
        _supplierMasterRepository = supplierMasterRepository;
    }

    public Task<IReadOnlyList<BsonDocument>> GetAllAsync()
    {
        return _supplierMasterRepository.GetAllAsync();
    }
}
