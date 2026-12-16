using MongoDB.Bson;
using OrderManagement.Models;

namespace OrderManagement.Managers.Interfaces;

public interface IOrderManager
{
    Task<Order?> CreateAsync(Order order);
    Task<PagedOrderGrid> GetGridAsync(int page, int pageSize);
    Task<Order?> GetByOrderIdAsync(long orderId);
    Task<OrderCreationOptions> GetCreationOptionsAsync();
    Task<IReadOnlyList<InventoryOption>> GetActiveInventoryOptionsAsync(
        string productCode);
    Task<BsonDocument?> GetCouponByCodeAsync(string couponCode);
    Task<bool> UpdateAsync(
        long orderId,
        string platformOrderId,
        string phone,
        string shipmentId,
        string orderStatusId,
        List<OrderItem> items);
}
