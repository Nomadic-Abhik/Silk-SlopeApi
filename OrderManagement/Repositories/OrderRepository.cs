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
        IMongoCollection<BsonDocument> inventoryMaster)
    {
        _orders = orders;
        _orderSequences = orderSequences;
        _orderStatuses = orderStatuses;
        _orderSources = orderSources;
        _paymentTypes = paymentTypes;
        _productMaster = productMaster;
        _categoryMaster = categoryMaster;
        _inventoryMaster = inventoryMaster;
    }

    public async Task<Order> CreateAsync(Order order)
    {
        order.OrderId = await GenerateOrderIdAsync(DateTime.UtcNow);
        await _orders.InsertOneAsync(order);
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
        var items = await _orders
            .Find(Builders<Order>.Filter.Empty)
            .Project<OrderGridItem>(projection)
            .SortByDescending(order => order.OrderId)
            .Skip((page - 1) * pageSize)
            .Limit(pageSize)
            .ToListAsync();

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

    public async Task<bool> UpdateAsync(
        long orderId,
        string orderStatusId,
        string phone,
        DateTime modifiedOn)
    {
        var update = Builders<Order>.Update
            .Set(order => order.OrderStatusId, orderStatusId)
            .Set(order => order.Phone, phone)
            .Set(order => order.ModifiedOn, modifiedOn);

        var result = await _orders.UpdateOneAsync(
            existing => existing.OrderId == orderId,
            update);

        return result.MatchedCount > 0;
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
