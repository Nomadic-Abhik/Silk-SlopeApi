using MongoDB.Bson;
using OrderManagement.Managers.Interfaces;
using OrderManagement.Models;
using OrderManagement.Repositories.Interfaces;

namespace OrderManagement.Managers;

public class OrderManager : IOrderManager
{
    private readonly IOrderRepository _orderRepository;

    public OrderManager(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    public Task<Order?> CreateAsync(Order order)
    {
        order.Id = ObjectId.GenerateNewId().ToString();
        order.AddedOn = DateTime.UtcNow;
        order.ModifiedOn = order.AddedOn;

        return _orderRepository.CreateAsync(order);
    }

    public Task<PagedOrderGrid> GetGridAsync(int page, int pageSize)
    {
        return _orderRepository.GetGridAsync(page, pageSize);
    }

    public Task<Order?> GetByOrderIdAsync(long orderId)
    {
        return _orderRepository.GetByOrderIdAsync(orderId);
    }

    public Task<OrderCreationOptions> GetCreationOptionsAsync()
    {
        return _orderRepository.GetCreationOptionsAsync();
    }

    public Task<IReadOnlyList<InventoryOption>> GetActiveInventoryOptionsAsync(
        string productCode)
    {
        return _orderRepository.GetActiveInventoryOptionsAsync(productCode);
    }

    public Task<BsonDocument?> GetCouponByCodeAsync(string couponCode)
    {
        return _orderRepository.GetCouponByCodeAsync(couponCode);
    }

    public Task<bool> UpdateAsync(
        long orderId,
        string platformOrderId,
        string phone,
        string shipmentId,
        string orderStatusId,
        List<OrderItem> items)
    {
        return _orderRepository.UpdateAsync(
            orderId,
            platformOrderId,
            phone,
            shipmentId,
            orderStatusId,
            items,
            DateTime.UtcNow);
    }
}
