using InventoryManagement.Models;
using InventoryManagement.Repositories.Interfaces;
using MongoDB.Bson;
using MongoDB.Driver;

namespace InventoryManagement.Repositories;

public class InventoryRepository : IInventoryRepository
{
    private readonly IMongoCollection<Inventory> _inventories;
    private readonly IMongoCollection<BsonDocument> _procurementMaster;

    public InventoryRepository(
        IMongoCollection<Inventory> inventories,
        IMongoCollection<BsonDocument> procurementMaster)
    {
        _inventories = inventories;
        _procurementMaster = procurementMaster;
    }

    public async Task<Inventory> UpsertAsync(Inventory inventory)
    {
        var filter = Builders<Inventory>.Filter.And(
            Builders<Inventory>.Filter.Eq(item => item.ProductCode, inventory.ProductCode),
            Builders<Inventory>.Filter.Eq(item => item.BatchNumber, inventory.BatchNumber));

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

        if (inventory.Remaining == 0)
        {
            var procurementFilter = Builders<BsonDocument>.Filter.And(
                Builders<BsonDocument>.Filter.Eq("inventoryRef", inventory.InventoryRef),
                Builders<BsonDocument>.Filter.Eq("productCode", inventory.ProductCode));

            await _procurementMaster.UpdateManyAsync(
                procurementFilter,
                Builders<BsonDocument>.Update.Set("status", "Stock Updated"));
        }

        return inventory;
    }
}
