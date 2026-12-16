namespace OrderManagement.Models;

public enum OrderStatusCode
{
    OrderPlaced = 1,
    OrderAccepted = 2,
    OrderShipped = 3,
    OrderDelivered = 4,
    OrderReturned = 5,
    OrderCancelled = 6,
    OrderClosed = 7
}
