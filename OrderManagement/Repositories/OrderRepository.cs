using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using MongoDB.Bson;
using MongoDB.Driver;
using OrderManagement.Models;
using OrderManagement.Repositories.Interfaces;

namespace OrderManagement.Repositories;

public class OrderRepository : IOrderRepository
{
    private readonly IMongoCollection<Order> _orders;
    private readonly IMongoCollection<BsonDocument> _orderSequences;
    private readonly IMongoCollection<BsonDocument> _orderStatuses;
    private readonly IMongoCollection<BsonDocument> _orderSources;
    private readonly IMongoCollection<BsonDocument> _paymentTypes;
    private readonly IMongoCollection<BsonDocument> _productMaster;
    private readonly IMongoCollection<BsonDocument> _categoryMaster;
    private readonly IMongoCollection<BsonDocument> _inventoryMaster;
    private readonly IMongoCollection<BsonDocument> _couponMaster;

    public OrderRepository(
        IMongoCollection<Order> orders,
        [FromKeyedServices("orderSequences")]
        IMongoCollection<BsonDocument> orderSequences,
        [FromKeyedServices("orderStatuses")]
        IMongoCollection<BsonDocument> orderStatuses,
        [FromKeyedServices("orderSources")]
        IMongoCollection<BsonDocument> orderSources,
        [FromKeyedServices("paymentTypes")]
        IMongoCollection<BsonDocument> paymentTypes,
        [FromKeyedServices("productMaster")]
        IMongoCollection<BsonDocument> productMaster,
        [FromKeyedServices("categoryMaster")]
        IMongoCollection<BsonDocument> categoryMaster,
        [FromKeyedServices("inventoryMaster")]
        IMongoCollection<BsonDocument> inventoryMaster,
        [FromKeyedServices("couponMaster")]
        IMongoCollection<BsonDocument> couponMaster)
    {
        _orders = orders;
        _orderSequences = orderSequences;
        _orderStatuses = orderStatuses;
        _orderSources = orderSources;
        _paymentTypes = paymentTypes;
        _productMaster = productMaster;
        _categoryMaster = categoryMaster;
        _inventoryMaster = inventoryMaster;
        _couponMaster = couponMaster;
    }

    public async Task<Order?> CreateAsync(Order order)
    {
        var deductInventory = IsOrderStatus(
            order.OrderStatusId,
            OrderStatusCode.OrderAccepted);
        order.InventoryDeducted = false;
        if (deductInventory
            && !await CanDeductInventoryAsync(order.Items))
        {
            return null;
        }

        order.OrderId = await GenerateOrderIdAsync(DateTime.UtcNow);
        await _orders.InsertOneAsync(order);

        if (deductInventory
            && !await DeductInventoryAsync(order.Items))
        {
            await _orders.DeleteOneAsync(
                existing => existing.OrderId == order.OrderId);
            return null;
        }

        if (deductInventory)
        {
            if (!await SetInventoryDeductedAsync(order.OrderId, true))
            {
                await RestoreInventoryAsync(order.Items);
                await _orders.DeleteOneAsync(
                    existing => existing.OrderId == order.OrderId);
                return null;
            }

            order.InventoryDeducted = true;
        }

        return order;
    }

    public async Task<PagedOrderGrid> GetGridAsync(int page, int pageSize)
    {
        var projection = Builders<Order>.Projection
            .Include(order => order.OrderId)
            .Include(order => order.PlatformOrderId)
            .Include(order => order.CustomerName)
            .Include(order => order.Phone)
            .Include(order => order.EmailId)
            .Include(order => order.OrderStatusId)
            .Exclude(order => order.Id);

        var totalCount = await _orders.CountDocumentsAsync(
            Builders<Order>.Filter.Empty);
        var allItems = await _orders
            .Find(Builders<Order>.Filter.Empty)
            .Project<OrderGridItem>(projection)
            .ToListAsync();

        var items = allItems
            .OrderByDescending(order => order.OrderId)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        return new PagedOrderGrid
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<Order?> GetByOrderIdAsync(long orderId)
    {
        return await _orders
            .Find(order => order.OrderId == orderId)
            .FirstOrDefaultAsync();
    }

    public async Task<OrderCreationOptions> GetCreationOptionsAsync()
    {
        var orderStatuses = await _orderStatuses
            .Find(Builders<BsonDocument>.Filter.Empty)
            .ToListAsync();
        var orderSources = await _orderSources
            .Find(Builders<BsonDocument>.Filter.Empty)
            .ToListAsync();
        var paymentTypes = await _paymentTypes
            .Find(Builders<BsonDocument>.Filter.Empty)
            .ToListAsync();
        var products = await _productMaster
            .Find(Builders<BsonDocument>.Filter.Empty)
            .ToListAsync();
        var categories = await _categoryMaster
            .Find(Builders<BsonDocument>.Filter.Empty)
            .ToListAsync();
        return new OrderCreationOptions
        {
            OrderStatuses = MapOptions(
                orderStatuses,
                ["status_code", "orderStatusId", "statusId", "id", "value", "_id"],
                ["status_name", "orderStatusName", "statusName", "name", "status"]),
            OrderSources = MapOptions(
                orderSources,
                ["value", "orderSourceId", "sourceId", "id", "_id"],
                ["source_name", "orderSourceName", "sourceName", "name", "source"]),
            PaymentTypes = MapOptions(
                paymentTypes,
                ["payment_type_id", "paymentTypeId", "paymentId", "id", "value", "_id"],
                ["payment_type", "paymentTypeName", "paymentName", "name", "paymentType"]),
            ProductCodes = MapProductOptions(products, categories)
        };
    }

    public async Task<IReadOnlyList<InventoryOption>>
        GetActiveInventoryOptionsAsync(string productCode)
    {
        var escapedProductCode = Regex.Escape(productCode.Trim());
        var inventoryFilter = Builders<BsonDocument>.Filter.And(
            Builders<BsonDocument>.Filter.Regex(
                "ProductCode",
                new BsonRegularExpression($"^{escapedProductCode}$", "i")),
            Builders<BsonDocument>.Filter.Gt("currentStock", 0));
        var inventories = await _inventoryMaster
            .Find(inventoryFilter)
            .ToListAsync();

        return MapInventoryOptions(inventories);
    }

    public async Task<BsonDocument?> GetCouponByCodeAsync(string couponCode)
    {
        var escapedCouponCode = Regex.Escape(couponCode.Trim());
        var couponCodePattern = new BsonRegularExpression(
            $"^{escapedCouponCode}$",
            "i");
        var filter = Builders<BsonDocument>.Filter.Or(
            Builders<BsonDocument>.Filter.Regex("couponCode", couponCodePattern),
            Builders<BsonDocument>.Filter.Regex("CouponCode", couponCodePattern),
            Builders<BsonDocument>.Filter.Regex("coupon_code", couponCodePattern),
            Builders<BsonDocument>.Filter.Regex("Coupon_Code", couponCodePattern));

        return await _couponMaster
            .Find(filter)
            .FirstOrDefaultAsync();
    }

    private async Task<bool> DeductInventoryAsync(
        IReadOnlyList<OrderItem> items)
    {
        if (!await CanDeductInventoryAsync(items))
        {
            return false;
        }

        var groupedItems = items
            .GroupBy(
                item => $"{item.ProductCode.Trim()}\u001f{item.BatchNumber}",
                StringComparer.OrdinalIgnoreCase)
            .Select(group => new
            {
                ProductCode = group.First().ProductCode.Trim(),
                BatchNumber = group.First().BatchNumber,
                Quantity = group.Sum(item => item.Quantity)
            })
            .ToList();

        var updates = groupedItems
            .Select(item =>
            {
                var escapedProductCode = Regex.Escape(item.ProductCode);
                var filter = Builders<BsonDocument>.Filter.And(
                    Builders<BsonDocument>.Filter.Regex(
                        "ProductCode",
                        new BsonRegularExpression($"^{escapedProductCode}$", "i")),
                    Builders<BsonDocument>.Filter.Eq(
                        "BatchNumber",
                        item.BatchNumber),
                    Builders<BsonDocument>.Filter.Gte(
                        "currentStock",
                        item.Quantity));
                var update = Builders<BsonDocument>.Update.Inc(
                    "currentStock",
                    -item.Quantity);

                return new UpdateOneModel<BsonDocument>(filter, update);
            })
            .Cast<WriteModel<BsonDocument>>()
            .ToList();

        var result = await _inventoryMaster.BulkWriteAsync(updates);
        return result.MatchedCount == groupedItems.Count;
    }

    private async Task<bool> RestoreInventoryAsync(
        IReadOnlyList<OrderItem> items)
    {
        var groupedItems = items
            .GroupBy(
                item => $"{item.ProductCode.Trim()}\u001f{item.BatchNumber}",
                StringComparer.OrdinalIgnoreCase)
            .Select(group => new
            {
                ProductCode = group.First().ProductCode.Trim(),
                BatchNumber = group.First().BatchNumber,
                Quantity = group.Sum(item => item.Quantity)
            })
            .ToList();

        var updates = groupedItems
            .Select(item =>
            {
                var escapedProductCode = Regex.Escape(item.ProductCode);
                var filter = Builders<BsonDocument>.Filter.And(
                    Builders<BsonDocument>.Filter.Regex(
                        "ProductCode",
                        new BsonRegularExpression($"^{escapedProductCode}$", "i")),
                    Builders<BsonDocument>.Filter.Eq(
                        "BatchNumber",
                        item.BatchNumber));
                var update = Builders<BsonDocument>.Update.Inc(
                    "currentStock",
                    item.Quantity);

                return new UpdateOneModel<BsonDocument>(filter, update);
            })
            .Cast<WriteModel<BsonDocument>>()
            .ToList();

        var result = await _inventoryMaster.BulkWriteAsync(updates);
        return result.MatchedCount == groupedItems.Count;
    }

    private async Task<bool> CanDeductInventoryAsync(
        IReadOnlyList<OrderItem> items)
    {
        var groupedItems = items
            .GroupBy(
                item => $"{item.ProductCode.Trim()}\u001f{item.BatchNumber}",
                StringComparer.OrdinalIgnoreCase)
            .Select(group => new
            {
                ProductCode = group.First().ProductCode.Trim(),
                BatchNumber = group.First().BatchNumber,
                Quantity = group.Sum(item => item.Quantity)
            });

        foreach (var item in groupedItems)
        {
            var escapedProductCode = Regex.Escape(item.ProductCode);
            var filter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Regex(
                    "ProductCode",
                    new BsonRegularExpression($"^{escapedProductCode}$", "i")),
                Builders<BsonDocument>.Filter.Eq(
                    "BatchNumber",
                    item.BatchNumber),
                Builders<BsonDocument>.Filter.Gte(
                    "currentStock",
                    item.Quantity));

            var existing = await _inventoryMaster
                .Find(filter)
                .FirstOrDefaultAsync();

            if (existing is null)
            {
                return false;
            }
        }

        return true;
    }

    public async Task<bool> UpdateAsync(
        long orderId,
        string platformOrderId,
        string phone,
        string shipmentId,
        string orderStatusId,
        List<OrderItem> items,
        DateTime modifiedOn)
    {
        var existingOrder = await _orders
            .Find(order => order.OrderId == orderId)
            .FirstOrDefaultAsync();
        if (existingOrder is null)
        {
            return false;
        }

        var inventoryWasDeducted = existingOrder.InventoryDeducted
            ?? IsInventoryDeductedStatus(existingOrder.OrderStatusId);
        var isTransitioningToAccepted =
            IsOrderStatus(orderStatusId, OrderStatusCode.OrderAccepted)
            && !inventoryWasDeducted;
        var isCancellingOrder =
            IsOrderStatus(orderStatusId, OrderStatusCode.OrderCancelled)
            && inventoryWasDeducted;

        var update = Builders<Order>.Update
            .Set(order => order.PlatformOrderId, platformOrderId)
            .Set(order => order.Phone, phone)
            .Set(order => order.ShipmentId, shipmentId)
            .Set(order => order.OrderStatusId, orderStatusId)
            .Set(order => order.Items, items)
            .Set(order => order.ModifiedOn, modifiedOn);

        if (isTransitioningToAccepted
            && !await CanDeductInventoryAsync(items))
        {
            return false;
        }

        var result = await _orders.UpdateOneAsync(
            existing => existing.OrderId == orderId,
            update);

        if (result.MatchedCount == 0)
        {
            return false;
        }

        if (isTransitioningToAccepted)
        {
            if (!await DeductInventoryAsync(items))
            {
                return false;
            }

            return await SetInventoryDeductedAsync(orderId, true);
        }

        if (isCancellingOrder)
        {
            if (!await RestoreInventoryAsync(existingOrder.Items))
            {
                return false;
            }

            return await SetInventoryDeductedAsync(orderId, false);
        }

        return true;
    }

    private async Task<bool> SetInventoryDeductedAsync(
        long orderId,
        bool inventoryDeducted)
    {
        var result = await _orders.UpdateOneAsync(
            order => order.OrderId == orderId,
            Builders<Order>.Update.Set(
                order => order.InventoryDeducted,
                inventoryDeducted));
        return result.MatchedCount > 0;
    }

    private static bool IsOrderStatus(
        string statusCode,
        OrderStatusCode expectedStatus)
    {
        return int.TryParse(
                statusCode,
                NumberStyles.Integer,
                CultureInfo.InvariantCulture,
                out var parsedStatusCode)
            && parsedStatusCode == (int)expectedStatus;
    }

    private static bool IsInventoryDeductedStatus(string statusCode)
    {
        return IsOrderStatus(statusCode, OrderStatusCode.OrderAccepted)
            || IsOrderStatus(statusCode, OrderStatusCode.OrderShipped)
            || IsOrderStatus(statusCode, OrderStatusCode.OrderDelivered)
            || IsOrderStatus(statusCode, OrderStatusCode.OrderReturned);
    }

    private async Task<long> GenerateOrderIdAsync(DateTime date)
    {
        var dateKey = date.ToString("ddyyyy", CultureInfo.InvariantCulture);
        var sequenceDocument = await _orderSequences.FindOneAndUpdateAsync(
            Builders<BsonDocument>.Filter.Eq("_id", dateKey),
            Builders<BsonDocument>.Update.Inc("sequence", 1),
            new FindOneAndUpdateOptions<BsonDocument>
            {
                IsUpsert = true,
                ReturnDocument = ReturnDocument.After
            });

        if (sequenceDocument is null
            || !sequenceDocument.TryGetValue("sequence", out var sequenceValue)
            || !int.TryParse(sequenceValue.ToString(), out var sequence))
        {
            throw new InvalidOperationException(
                $"Could not generate an order ID for date '{dateKey}'.");
        }

        var orderId = $"{dateKey}{sequence:D4}";
        if (!long.TryParse(orderId, NumberStyles.None, CultureInfo.InvariantCulture, out var generatedOrderId))
        {
            throw new InvalidOperationException(
                $"The generated order ID '{orderId}' is not a valid integer.");
        }

        return generatedOrderId;
    }

    private static List<LookupOption> MapOptions(
        IReadOnlyList<BsonDocument> documents,
        IReadOnlyList<string> valueFields,
        IReadOnlyList<string> nameFields,
        IReadOnlyList<string>? weightFields = null)
    {
        var options = new List<LookupOption>();

        foreach (var document in documents)
        {
            var value = GetFieldValue(document, valueFields);
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var name = GetFieldValue(document, nameFields);
            options.Add(new LookupOption
            {
                Name = string.IsNullOrWhiteSpace(name) ? value : name,
                Value = value,
                Weight = weightFields is null
                    ? null
                    : ParseDecimal(GetFieldValue(document, weightFields))
            });
        }

        return options;
    }

    private static List<LookupOption> MapProductOptions(
        IReadOnlyList<BsonDocument> products,
        IReadOnlyList<BsonDocument> categories)
    {
        var categoryNames = categories
            .Select(category => new
            {
                Code = GetFieldValue(category, ["categoryCode"]),
                Name = GetFieldValue(category, ["categoryName", "category_name"])
            })
            .Where(category => !string.IsNullOrWhiteSpace(category.Code))
            .ToDictionary(
                category => category.Code,
                category => category.Name,
                StringComparer.OrdinalIgnoreCase);

        var options = new List<LookupOption>();

        foreach (var product in products)
        {
            var value = GetFieldValue(product, ["productCode"]);
            if (string.IsNullOrWhiteSpace(value))
            {
                continue;
            }

            var name = GetFieldValue(product, ["productName", "product_name"]);
            var categoryCode = GetFieldValue(product, ["categoryCode"]);
            categoryNames.TryGetValue(categoryCode, out var categoryName);

            options.Add(new LookupOption
            {
                Name = string.IsNullOrWhiteSpace(name) ? value : name,
                Value = value,
                Weight = ParseDecimal(
                    GetFieldValue(product, ["productWeight", "product_weight"])),
                CategoryName = string.IsNullOrWhiteSpace(categoryName)
                    ? null
                    : categoryName
            });
        }

        return options;
    }

    private static List<InventoryOption> MapInventoryOptions(
        IReadOnlyList<BsonDocument> inventories)
    {
        var options = new List<InventoryOption>();

        foreach (var inventory in inventories)
        {
            var batchNumber = GetFieldValue(
                inventory,
                ["BatchNumber", "batchNumber"]);
            var mrp = ParseInt(GetFieldValue(inventory, ["Mrp", "mrp"]));

            if (string.IsNullOrWhiteSpace(batchNumber) || mrp is null)
            {
                continue;
            }   

            options.Add(new InventoryOption
            {
                BatchNumber = batchNumber,
                Mrp = mrp.Value
            });
        }

        return options;
    }

    private static string GetFieldValue(
        BsonDocument document,
        IReadOnlyList<string> fieldNames)
    {
        foreach (var fieldName in fieldNames)
        {
            var element = document.Elements.FirstOrDefault(
                item => item.Name.Equals(fieldName, StringComparison.OrdinalIgnoreCase));

            var value = element.Value?.ToString();
            if (!string.IsNullOrEmpty(element.Name)
                && element.Value is not null
                && !element.Value.IsBsonNull
                && !string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return string.Empty;
    }

    private static decimal? ParseDecimal(string value)
    {
        return decimal.TryParse(
            value,
            NumberStyles.Number,
            CultureInfo.InvariantCulture,
            out var parsed)
            ? parsed
            : null;
    }

    private static int? ParseInt(string value)
    {
        return int.TryParse(
            value,
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out var parsed)
            ? parsed
            : null;
    }
}
