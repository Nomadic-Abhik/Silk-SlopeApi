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
        var statuses = await _procurementStatuses
            .Find(Builders<BsonDocument>.Filter.Empty)
            .ToListAsync();

        return statuses
            .OrderBy(status =>
                status.TryGetValue("statusCode", out var statusCode)
                    ? statusCode.ToString()
                    : string.Empty,
                StringComparer.Ordinal)
            .ToList();
    }

    public Task<PagedProcurementOrders> GetActiveProcurementOrderAsync(int page, int pageSize)
    {
        return GetProcurementOrdersAsync(active: true, page, pageSize);
    }

    public Task<PagedProcurementOrders> GetPastProcurementOrderAsync(int page, int pageSize)
    {
        return GetProcurementOrdersAsync(active: false, page, pageSize);
    }

    public async Task<BsonDocument> AddProcurementAsync(BsonDocument procurement)
    {
        procurement["_id"] = ObjectId.GenerateNewId();
        await _procurementMaster.InsertOneAsync(procurement);
        return procurement;
    }

    public async Task<bool> UpdateProcurementByIdAsync(string id, BsonDocument procurement)
    {
        var update = Builders<BsonDocument>.Update.Combine(
            procurement.Select(field => Builders<BsonDocument>.Update.Set(field.Name, field.Value)));

        var result = await _procurementMaster.UpdateOneAsync(
            Builders<BsonDocument>.Filter.Eq("_id", ObjectId.Parse(id)),
            update);

        return result.MatchedCount > 0;
    }

    private async Task<PagedProcurementOrders> GetProcurementOrdersAsync(bool active, int page, int pageSize)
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

        var skip = (long)(page - 1) * pageSize;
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
            }),
            new BsonDocument("$facet", new BsonDocument
            {
                {
                    "items", new BsonArray
                    {
                        new BsonDocument("$sort", new BsonDocument("_id", 1)),
                        new BsonDocument("$skip", skip),
                        new BsonDocument("$limit", pageSize)
                    }
                },
                {
                    "totalCount", new BsonArray
                    {
                        new BsonDocument("$count", "count")
                    }
                }
            })
        };

        var result = await _procurementMaster.Aggregate<BsonDocument>(pipeline).SingleAsync();
        var items = result["items"].AsBsonArray
            .Select(item => item.AsBsonDocument)
            .ToList();
        var totalCountResults = result["totalCount"].AsBsonArray;
        var totalCount = totalCountResults.Count == 0
            ? 0
            : totalCountResults[0]["count"].ToInt64();

        return new PagedProcurementOrders
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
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