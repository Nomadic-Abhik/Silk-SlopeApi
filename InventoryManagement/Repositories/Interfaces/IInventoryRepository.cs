using InventoryManagement.Models;
using MongoDB.Bson;

namespace InventoryManagement.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<Inventory> UpsertAsync(Inventory inventory);
    Task<IReadOnlyList<BsonDocument>> GetInventoryListAsync(string currentState, string productCode);
}
