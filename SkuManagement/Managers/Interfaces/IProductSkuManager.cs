using SkuManagement.Models;

namespace SkuManagement.Interfaces;

public interface IProductSkuManager
{
    Task<IReadOnlyList<ProductSku>> GetAllAsync();

    Task<ProductSku?> GetByProductCodeAsync(string productCode);

    Task<bool> CreateAsync(ProductSku productSku);

    Task<bool> UpdateAsync(ProductSku productSku);

    Task<bool> DeleteAsync(string productCode);
}
