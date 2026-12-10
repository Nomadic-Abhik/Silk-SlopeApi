using InventoryManagement.Managers.Interfaces;
using InventoryManagement.Models;
using InventoryManagement.Repositories.Interfaces;
using MongoDB.Bson;

namespace InventoryManagement.Managers;

public class InventoryManager : IInventoryManager
{
    private readonly IInventoryRepository _inventoryRepository;

    public InventoryManager(IInventoryRepository inventoryRepository)
    {
        _inventoryRepository = inventoryRepository;
    }

    public Task<Inventory> UpsertAsync(Inventory inventory)
    {
        inventory.Id = ObjectId.GenerateNewId().ToString();
        inventory.AddedOn = DateTime.UtcNow;
        inventory.ModifiedOn = inventory.AddedOn;
        return _inventoryRepository.UpsertAsync(inventory);
    }

    public Task<IReadOnlyList<BsonDocument>> GetInventoryListAsync(string currentState, string productCode)
    {
        return _inventoryRepository.GetInventoryListAsync(currentState, productCode);
    }

    public Task<string?> ValidateBatchMrpAsync(string productCode, string batchNumber, decimal mrp)
    {
        return _inventoryRepository.ValidateBatchMrpAsync(productCode, batchNumber, mrp);
    }
}
