using InventoryManagement.Models;
using MongoDB.Bson;

namespace InventoryManagement.Managers.Interfaces;

public interface IInventoryManager
{
    Task<Inventory> UpsertAsync(Inventory inventory);
    Task<IReadOnlyList<BsonDocument>> GetInventoryListAsync(string currentState, string productCode);
    Task<string?> ValidateBatchMrpAsync(string productCode, string batchNumber, decimal mrp);
}
