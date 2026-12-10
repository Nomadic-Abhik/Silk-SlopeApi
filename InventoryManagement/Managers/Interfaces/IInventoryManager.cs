using InventoryManagement.Models;

namespace InventoryManagement.Managers.Interfaces;

public interface IInventoryManager
{
    Task<Inventory> UpsertAsync(Inventory inventory);
}
