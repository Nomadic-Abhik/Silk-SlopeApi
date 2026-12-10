using InventoryManagement.Models;
using MongoDB.Bson;

namespace InventoryManagement.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<Inventory> UpsertAsync(Inventory inventory);
    Task<string?> ValidateBatchMrpAsync(string productCode, string batchNumber, decimal mrp);
    Task<IReadOnlyList<BsonDocument>> GetInventoryListAsync(string currentState, string productCode);
}
