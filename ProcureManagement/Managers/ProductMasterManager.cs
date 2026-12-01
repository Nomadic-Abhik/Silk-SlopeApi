using MongoDB.Bson;
using ProcureManagement.Repositories;

namespace ProcureManagement.Managers;

public class ProductMasterManager : IProductMasterManager
{
    private readonly IProductMasterRepository _productMasterRepository;

    public ProductMasterManager(IProductMasterRepository productMasterRepository)
    {
        _productMasterRepository = productMasterRepository;
    }

    public Task<IReadOnlyList<BsonDocument>> GetAllProductByCodeAsync(string productCode)
    {
        return _productMasterRepository.GetAllProductByCodeAsync(productCode);
    }

    public Task<IReadOnlyList<BsonDocument>> GetAllProductCodesAndNamesAsync()
    {
        return _productMasterRepository.GetAllProductCodesAndNamesAsync();
    }

    public Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync()
    {
        return _productMasterRepository.GetAllProcurementStatusesAsync();
    }
}
