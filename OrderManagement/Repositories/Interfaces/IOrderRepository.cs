using OrderManagement.Models;

namespace OrderManagement.Repositories.Interfaces;

public interface IOrderRepository
{
    Task<Order> CreateAsync(Order order);
    Task<PagedOrderGrid> GetGridAsync(int page, int pageSize);
    Task<Order?> GetByOrderIdAsync(long orderId);
    Task<OrderCreationOptions> GetCreationOptionsAsync();
    Task<IReadOnlyList<InventoryOption>> GetActiveInventoryOptionsAsync(
        string productCode);
    Task<bool> UpdateAsync(
        long orderId,
        string orderStatusId,
        string phone,
        DateTime modifiedOn);
}
