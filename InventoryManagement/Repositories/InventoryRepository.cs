using InventoryManagement.Models;
using InventoryManagement.Repositories.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryManagement.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly IMongoCollection<Inventory> _inventories;
    private readonly IMongoCollection<BsonDocument> _procurementMaster;
    private readonly IMongoCollection<BsonDocument> _productMaster;

    public InventoryRepository(
        IMongoCollection<Inventory> inventories,
        [FromKeyedServices("procurementMaster")]
        IMongoCollection<BsonDocument> procurementMaster,
        [FromKeyedServices("productMaster")]
        IMongoCollection<BsonDocument> productMaster)
    {
        _inventories = inventories;
        _procurementMaster = procurementMaster;
        _productMaster = productMaster;
    }

    public async Task<Inventory> UpsertAsync(Inventory inventory)
    {
        var filter = Builders<Inventory>.Filter.And(
            Builders<Inventory>.Filter.Eq(item => item.ProductCode, inventory.ProductCode),
            Builders<Inventory>.Filter.Eq(item => item.BatchNumber, inventory.BatchNumber));

        var existing = await _inventories.Find(filter).FirstOrDefaultAsync();
        inventory.CurrentStock = (existing?.CurrentStock ?? 0)
            + inventory.CurrentlyProcessing;

        var update = Builders<Inventory>.Update
            .Set(item => item.InventoryRef, inventory.InventoryRef)
            .Set(item => item.Mrp, inventory.Mrp)
            .Set(item => item.CurrentStock, inventory.CurrentStock)
            .Set(item => item.ModifiedOn, inventory.ModifiedOn)
            .SetOnInsert(item => item.Id, inventory.Id)
            .SetOnInsert(item => item.AddedOn, inventory.AddedOn);

        await _inventories.UpdateOneAsync(
            filter,
            update,
            new UpdateOptions { IsUpsert = true });

        if (inventory.Remaining <= 0)
        {
            var procurementFilter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Eq("inventoryRef", inventory.InventoryRef),
                    Builders<BsonDocument>.Filter.Eq("InventoryRef", inventory.InventoryRef)),
                Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Eq("productCode", inventory.ProductCode),
                    Builders<BsonDocument>.Filter.Eq("ProductCode", inventory.ProductCode)),
                Builders<BsonDocument>.Filter.Or(
                    Builders<BsonDocument>.Filter.Regex(
                        "status",
                        new BsonRegularExpression("^Delivered$", "i")),
                    Builders<BsonDocument>.Filter.Regex(
                        "Status",
                        new BsonRegularExpression("^Delivered$", "i"))));

            await _procurementMaster.UpdateManyAsync(
                procurementFilter,
                Builders<BsonDocument>.Update.Set("status", "Stock Updated"));
        }

        return inventory;
    }

    public async Task<string?> ValidateBatchMrpAsync(
        string productCode,
        string batchNumber,
        int mrp)
    {
        var filter = Builders<Inventory>.Filter.And(
            Builders<Inventory>.Filter.Eq(item => item.ProductCode, productCode),
            Builders<Inventory>.Filter.Eq(item => item.BatchNumber, batchNumber));

        var existing = await _inventories.Find(filter).FirstOrDefaultAsync();
        if (existing is not null && existing.Mrp != mrp)
        {
            return $"Batch number '{batchNumber}' already exists for product code '{productCode}' with MRP '{existing.Mrp}'.";
        }

        return null;
    }

    public async Task<IReadOnlyList<BsonDocument>> GetInventoryListAsync(
        string currentState,
        string productCode)
    {
        var active = currentState.Equals("Active", StringComparison.OrdinalIgnoreCase);
        var stockFilter = active
            ? new BsonDocument("$gt", 0)
            : new BsonDocument("$eq", 0);
        var escapedProductCode = Regex.Escape(productCode.Trim());

        var pipeline = new[]
        {
            new BsonDocument("$match", new BsonDocument
            {
                { "ProductCode", new BsonRegularExpression($"^{escapedProductCode}$", "i") },
                { "currentStock", stockFilter }
            }),
            new BsonDocument("$lookup", new BsonDocument
            {
                { "from", _productMaster.CollectionNamespace.CollectionName },
                { "localField", "ProductCode" },
                { "foreignField", "productCode" },
                { "as", "matchingProducts" }
            }),
            new BsonDocument("$set", new BsonDocument
            {
                { "productName",
                    new BsonDocument("$ifNull", new BsonArray
                    {
                        new BsonDocument("$arrayElemAt", new BsonArray
                        {
                            "$matchingProducts.product_name",
                            0
                        }),
                        new BsonDocument("$arrayElemAt", new BsonArray
                        {
                            "$matchingProducts.productName",
                            0
                        })
                    })
                },
                { "productWeight",
                    new BsonDocument("$ifNull", new BsonArray
                    {
                        new BsonDocument("$arrayElemAt", new BsonArray
                        {
                            "$matchingProducts.productWeight",
                            0
                        }),
                        new BsonDocument("$arrayElemAt", new BsonArray
                        {
                            "$matchingProducts.product_weight",
                            0
                        })
                    })
                }
            }),
            new BsonDocument("$project", new BsonDocument
            {
                { "_id", 0 },
                { "productCode", "$ProductCode" },
                { "productName", 1 },
                { "productWeight", 1 },
                { "batchNumber", "$BatchNumber" },
                { "mrp", "$Mrp" },
                { "currentStock", 1 },
                { "addedOn", "$AddedOn" },
                { "modifiedOn", "$ModifiedOn" },
                { "inventoryRef", "$InventoryRef" }
            })
        };

        return await _inventories.Database
            .GetCollection<BsonDocument>(_inventories.CollectionNamespace.CollectionName)
            .Aggregate<BsonDocument>(pipeline)
            .ToListAsync();
    }
}
