using MongoDB.Bson;
using MongoDB.Bson.IO;
using MongoDB.Driver;
using ProcureManagement.Models;

namespace ProcureManagement.Repositories;

public class ProductMasterRepository : IProductMasterRepository
{
    private readonly IMongoCollection<BsonDocument> _productMaster;
    private readonly IMongoCollection<BsonDocument> _procurementStatuses;
    private readonly string _processMasterCollectionName;
    private readonly string _categoryMasterCollectionName;

    public ProductMasterRepository(IMongoDatabase database, MongoDbSettings settings)
    {
        _productMaster = database.GetCollection<BsonDocument>(settings.ProductMasterCollectionName);
        _procurementStatuses = database.GetCollection<BsonDocument>(
            settings.ProcurementStatusCollectionName);
        _processMasterCollectionName = settings.ProcessMasterCollectionName;
        _categoryMasterCollectionName = settings.CategoryMasterCollectionName;
    }

    public async Task<IReadOnlyList<BsonDocument>> GetAllProductByCodeAsync(string productCode)
    {
        var pipeline = new[]
        {
            new BsonDocument("$match", new BsonDocument("productCode", productCode)),
            new BsonDocument("$lookup", new BsonDocument
            {
                { "from", _processMasterCollectionName },
                { "localField", "processCode" },
                { "foreignField", "processCode" },
                { "as", "matchingProcesses" }
            }),
            new BsonDocument("$lookup", new BsonDocument
            {
                { "from", _categoryMasterCollectionName },
                { "localField", "categoryCode" },
                { "foreignField", "categoryCode" },
                { "as", "matchingCategories" }
            }),
            new BsonDocument("$match", new BsonDocument(
                "matchingProcesses.0",
                new BsonDocument("$exists", true))),
            new BsonDocument("$replaceRoot", new BsonDocument("newRoot",
                new BsonDocument("$mergeObjects", new BsonArray
                {
                    new BsonDocument
                    {
                        { "processCode", "$processCode" },
                        {
                            "ProcessName",
                            new BsonDocument("$arrayElemAt", new BsonArray
                            {
                                "$matchingProcesses.processName",
                                0
                            })
                        },
                        { "categoryCode", "$categoryCode" },
                        {
                            "CategoryName",
                            new BsonDocument("$arrayElemAt", new BsonArray
                            {
                                "$matchingCategories.categoryName",
                                0
                            })
                        }
                    },
                    "$$ROOT"
                }))),
            new BsonDocument("$project", new BsonDocument
            {
                { "matchingProcesses", 0 },
                { "matchingCategories", 0 }
            })
        };

        return await _productMaster.Aggregate<BsonDocument>(pipeline).ToListAsync();
    }

    public async Task<IReadOnlyList<BsonDocument>> GetAllProductCodesAndNamesAsync()
    {
        var projection = new BsonDocument("$project", new BsonDocument
        {
            { "_id", 0 },
            { "productCode", "$productCode" },
            { "productName", "$product_name" }
        });

        return await _productMaster
            .Aggregate<BsonDocument>(new[] { projection })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<BsonDocument>> GetAllProcurementStatusesAsync()
    {
        return await _procurementStatuses
            .Find(Builders<BsonDocument>.Filter.Empty)
            .Sort(Builders<BsonDocument>.Sort.Ascending("status"))
            .ToListAsync();
    }
}
