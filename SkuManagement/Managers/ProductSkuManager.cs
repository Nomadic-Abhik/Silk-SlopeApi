using MongoDB.Bson;
using SkuManagement.Interfaces;
using SkuManagement.Models;

namespace SkuManagement.Managers;

public class ProductSkuManager : IProductSkuManager
{
    private readonly IProductSkuRepository _productSkuRepository;

    public ProductSkuManager(IProductSkuRepository productSkuRepository)
    {
        _productSkuRepository = productSkuRepository;
    }

    public Task<IReadOnlyList<ProductSku>> GetAllAsync()
    {
        return _productSkuRepository.GetAllAsync();
    }

    public Task<ProductSku?> GetByProductCodeAsync(string productCode)
    {
        return _productSkuRepository.GetByProductCodeAsync(productCode);
    }

    public Task<bool> CreateAsync(ProductSku productSku)
    {
        productSku.Id = ObjectId.GenerateNewId().ToString();
        productSku.AddedOn = DateTime.UtcNow;
        productSku.ModifiedOn = productSku.AddedOn;

        return _productSkuRepository.CreateAsync(productSku);
    }

    public async Task<bool> UpdateAsync(ProductSku productSku)
    {
        var existingProductSku = await _productSkuRepository
            .GetByProductCodeAsync(productSku.ProductCode);

        if (existingProductSku is null)
        {
            return false;
        }

        productSku.Id = existingProductSku.Id;
        productSku.AddedBy = existingProductSku.AddedBy;
        productSku.AddedOn = existingProductSku.AddedOn;
        productSku.ModifiedOn = DateTime.UtcNow;

        return await _productSkuRepository.UpdateAsync(productSku);
    }

    public Task<bool> DeleteAsync(string productCode)
    {
        return _productSkuRepository.DeleteAsync(productCode);
    }
}
