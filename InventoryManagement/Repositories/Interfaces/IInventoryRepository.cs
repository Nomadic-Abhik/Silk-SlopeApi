using InventoryManagement.Models;

namespace InventoryManagement.Repositories.Interfaces;

public interface IInventoryRepository
{
    Task<Inventory> UpsertAsync(Inventory inventory);
}
