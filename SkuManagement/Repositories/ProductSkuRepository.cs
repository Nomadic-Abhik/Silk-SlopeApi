using MongoDB.Driver;
using MongoDB.Driver.Core;
using MongoDB.Driver.Core.Servers;
using SkuManagement.Interfaces;
using SkuManagement.Models;

namespace SkuManagement.Repositories;

public class ProductSkuRepository : IProductSkuRepository
{
    private readonly IMongoCollection<ProductSku> _productSkus;

    public ProductSkuRepository(IMongoCollection<ProductSku> productSkus)
    {
        _productSkus = productSkus;
    }

    public async Task InitializeAsync()
    {
        var productCodeIndex = new CreateIndexModel<ProductSku>(
            Builders<ProductSku>.IndexKeys.Ascending(productSku => productSku.ProductCode),
            new CreateIndexOptions { Unique = true });
        await _productSkus.Indexes.CreateOneAsync(productCodeIndex);
    }

    public async Task<IReadOnlyList<ProductSku>> GetAllAsync()
    {
        return await _productSkus.Find(Builders<ProductSku>.Filter.Empty).ToListAsync();
    }

    public async Task<ProductSku?> GetByProductCodeAsync(string productCode)
    {
        return await _productSkus
            .Find(productSku => productSku.ProductCode == productCode)
            .FirstOrDefaultAsync();
    }

    public async Task<bool> CreateAsync(ProductSku productSku)
    {
        try
        {
            await _productSkus.InsertOneAsync(productSku);
            return true;
        }
        catch (MongoWriteException exception)
            when (exception.WriteError?.Category == ServerErrorCategory.DuplicateKey)
        {
            return false;
        }
    }

    public async Task<bool> UpdateAsync(ProductSku productSku)
    {
        var result = await _productSkus.ReplaceOneAsync(
            existing => existing.ProductCode == productSku.ProductCode,
            productSku);

        return result.MatchedCount > 0;
    }

    public async Task<bool> DeleteAsync(string productCode)
    {
        var result = await _productSkus.DeleteOneAsync(
            productSku => productSku.ProductCode == productCode);

        return result.DeletedCount > 0;
    }
}
