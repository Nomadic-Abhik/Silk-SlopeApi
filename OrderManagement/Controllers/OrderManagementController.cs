using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using OrderManagement.Managers.Interfaces;
using OrderManagement.Models;

namespace OrderManagement.Controllers;

[ApiController]
[Route("api/OrderManagement")]
public class OrderManagementController : ControllerBase
{
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 100;

    private readonly IOrderManager _orderManager;

    public OrderManagementController(IOrderManager orderManager)
    {
        _orderManager = orderManager;
    }

    [HttpPost("add-order")]
    public async Task<ActionResult<Order>> AddOrder([FromBody] Order order)
    {
        var created = await _orderManager.CreateAsync(order);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpGet("fetch-orders")]
    public async Task<ActionResult<PagedOrderGrid>> FetchOrders(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize)
    {
        if (page < 1)
        {
            return BadRequest("Page must be greater than or equal to 1.");
        }

        if (pageSize < 1 || pageSize > MaximumPageSize)
        {
            return BadRequest(
                $"Page size must be between 1 and {MaximumPageSize}.");
        }

        var orders = await _orderManager.GetGridAsync(page, pageSize);
        return Ok(orders);
    }

    [HttpGet("fetch-order/{orderId:long}")]
    public async Task<ActionResult<Order>> FetchOrder(long orderId)
    {
        var order = await _orderManager.GetByOrderIdAsync(orderId);
        return order is null ? NotFound() : Ok(order);
    }
    //fetching all the order creation options like payment method, shipping methods, Product Details to be used in the frontend for creating a new order.
    [HttpGet("fetch-order-options")]
    public async Task<ActionResult<OrderCreationOptions>> FetchOrderOptions()
    {
        var options = await _orderManager.GetCreationOptionsAsync();
        return Ok(options);
    }

    [HttpGet("fetch-inventory-options")]
    public async Task<ActionResult<IReadOnlyList<InventoryOption>>> FetchInventoryOptions(
        [FromQuery] string productCode)
    {
        if (string.IsNullOrWhiteSpace(productCode))
        {
            return BadRequest("Product code is required.");
        }

        var options = await _orderManager
            .GetActiveInventoryOptionsAsync(productCode.Trim());
        return Ok(options);
    }

    [HttpGet("fetch-coupon/{couponCode}")]
    public async Task<IActionResult> FetchCoupon(string couponCode)
    {
        if (string.IsNullOrWhiteSpace(couponCode))
        {
            return BadRequest("Coupon code is required.");
        }

        var coupon = await _orderManager.GetCouponByCodeAsync(couponCode.Trim());
        if (coupon is null)
        {
            return NotFound();
        }

        var json = coupon.ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });
        return Content(json, "application/json");
    }

    [HttpPut("edit-order/{orderId:long}")]
    public async Task<IActionResult> EditOrder(
        long orderId,
        [FromBody] EditOrderRequest request)
    {
        var updated = await _orderManager.UpdateAsync(
            orderId,
            request.PlatformOrderId,
            request.Phone,
            request.ShipmentId,
            request.OrderStatusId,
            request.Items);
        return updated ? NoContent() : NotFound();
    }
}
