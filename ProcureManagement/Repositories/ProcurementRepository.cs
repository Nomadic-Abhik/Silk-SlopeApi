using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;
using ProcureManagement.Models;

namespace ProcureManagement.Repositories;

public class ProcurementRepository : IProcurementRepository
{
    private readonly IMongoCollection<BsonDocument> _procurementMaster;
    private readonly IMongoCollection<BsonDocument> _procurementStatuses;
    private readonly string _productMasterCollectionName;
    private readonly string _categoryMasterCollectionName;
    private readonly string _processMasterCollectionName;

    public ProcurementRepository(IMongoDatabase database, MongoDbSettings settings)
    {
        _procurementMaster = database.GetCollection<BsonDocument>(
            settings.ProcurementMasterCollectionName);
        _procurementStatuses = database.GetCollection<BsonDocument>(
            settings.ProcurementStatusCollectionName);
        _productMasterCollectionName = settings.ProductMasterCollectionName;
        _categoryMasterCollectionName = settings.CategoryMasterCollectionName;
        _processMasterCollectionName = settings.ProcessMasterCollectionName;
    }

    public async Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync()
    {
        return await _procurementStatuses
            .Find(Builders<BsonDocument>.Filter.Empty)
            .Sort(Builders<BsonDocument>.Sort.Ascending("status"))
            .ToListAsync();
    }

    public Task<IReadOnlyList<BsonDocument>> GetActiveProcurementOrderAsync()
    {
        return GetProcurementOrdersAsync(active: true);
    }

    public Task<IReadOnlyList<BsonDocument>> GetPastProcurementOrderAsync()
    {
        return GetProcurementOrdersAsync(active: false);
    }

    private async Task<IReadOnlyList<BsonDocument>> GetProcurementOrdersAsync(bool active)
    {
        var statusName = new BsonDocument("$toLower", new BsonDocument("$trim",
            new BsonDocument("input", new BsonDocument("$toString",
                new BsonDocument("$ifNull", new BsonArray
                {
                    "$StatusName",
                    new BsonDocument("$ifNull", new BsonArray
                    {
                        "$Status",
                        new BsonDocument("$ifNull", new BsonArray { "$status", "" })
                    })
                })))));

        var excludedStatus = new BsonDocument("$in", new BsonArray
        {
            statusName,
            new BsonArray { "accounted & closed" }
        });

        var pipeline = new[]
        {
            new BsonDocument("$set", new BsonDocument("__procurementStatusKey",
                new BsonDocument("$ifNull", new BsonArray { "$Status", "$status" }))),
            Lookup(_productMasterCollectionName, "productCode", "productCode", "matchingProducts"),
            Lookup(_categoryMasterCollectionName, "categoryCode", "categoryCode", "matchingCategories"),
            Lookup(_processMasterCollectionName, "processCode", "processCode", "matchingProcesses"),
            Lookup(_procurementStatuses.CollectionNamespace.CollectionName, "__procurementStatusKey", "status", "matchingStatuses"),
            new BsonDocument("$set", new BsonDocument
            {
                { "product_name", new BsonDocument("$arrayElemAt", new BsonArray { "$matchingProducts.product_name", 0 }) },
                { "productName", new BsonDocument("$arrayElemAt", new BsonArray { "$matchingProducts.product_name", 0 }) },
                { "CategoryName", new BsonDocument("$arrayElemAt", new BsonArray { "$matchingCategories.categoryName", 0 }) },
                { "ProcessName", new BsonDocument("$arrayElemAt", new BsonArray { "$matchingProcesses.processName", 0 }) },
                { "StatusName", new BsonDocument("$arrayElemAt", new BsonArray { "$matchingStatuses.status", 0 }) }
            }),
            new BsonDocument("$match", new BsonDocument("$expr",
                active
                    ? new BsonDocument("$not", new BsonArray { excludedStatus })
                    : excludedStatus)),
            new BsonDocument("$project", new BsonDocument
            {
                { "matchingProducts", 0 },
                { "matchingCategories", 0 },
                { "matchingProcesses", 0 },
                { "matchingStatuses", 0 },
                { "__procurementStatusKey", 0 }
            })
        };

        return await _procurementMaster.Aggregate<BsonDocument>(pipeline).ToListAsync();
    }

    private static BsonDocument Lookup(
        string collectionName,
        string localField,
        string foreignField,
        string asField)
    {
        return new BsonDocument("$lookup", new BsonDocument
        {
            { "from", collectionName },
            { "localField", localField },
            { "foreignField", foreignField },
            { "as", asField }
        });
    }
}