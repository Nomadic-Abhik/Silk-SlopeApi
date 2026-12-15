using MongoDB.Bson;
using MongoDB.Driver;
using OrderManagement.Managers;
using OrderManagement.Managers.Interfaces;
using OrderManagement.Models;
using OrderManagement.Repositories;
using OrderManagement.Repositories.Interfaces;

var builder = WebApplication.CreateBuilder(args); 

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowedOrigins = builder.Configuration
            .GetSection("Cors:AllowedOrigins")
            .Get<string[]>() ?? Array.Empty<string>();

        if (allowedOrigins.Length > 0)
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy.AllowAnyHeader().AllowAnyMethod();
    });
});

var mongoSettings = new MongoDbSettings
{
    ConnectionString = builder.Configuration["MongoDbSettings:ConnectionString"]
        ?? builder.Configuration["MongoDb:ConnectionString"]
        ?? string.Empty,
    DatabaseName = builder.Configuration["MongoDbSettings:DatabaseName"]
        ?? builder.Configuration["MongoDb:DatabaseName"]
        ?? string.Empty,
    OrderCollectionName = builder.Configuration["MongoDbSettings:OrderCollectionName"]
        ?? builder.Configuration["MongoDb:OrderCollectionName"]
        ?? string.Empty,
    OrderSequenceCollectionName = builder.Configuration["MongoDbSettings:OrderSequenceCollectionName"]
        ?? builder.Configuration["MongoDb:OrderSequenceCollectionName"]
        ?? string.Empty,
    OrderStatusCollectionName = builder.Configuration["MongoDbSettings:OrderStatusCollectionName"]
        ?? builder.Configuration["MongoDb:OrderStatusCollectionName"]
        ?? string.Empty,
    OrderSourceCollectionName = builder.Configuration["MongoDbSettings:OrderSourceCollectionName"]
        ?? builder.Configuration["MongoDb:OrderSourceCollectionName"]
        ?? string.Empty,
    OrderPaymentCollectionName = builder.Configuration["MongoDbSettings:OrderPaymentCollectionName"]
        ?? builder.Configuration["MongoDb:OrderPaymentCollectionName"]
        ?? builder.Configuration["MongoDb:PaymentTypeCollectionName"]
        ?? string.Empty,
    ProductMasterCollectionName = builder.Configuration["MongoDbSettings:ProductMasterCollectionName"]
        ?? builder.Configuration["MongoDb:ProductMasterCollectionName"]
        ?? string.Empty,
    CategoryMasterCollectionName = builder.Configuration["MongoDbSettings:CategoryMasterCollectionName"]
        ?? builder.Configuration["MongoDb:CategoryMasterCollectionName"]
        ?? string.Empty,
    InventoryCollectionName = builder.Configuration["MongoDbSettings:InventoryCollectionName"]
        ?? builder.Configuration["MongoDb:InventoryCollectionName"]
        ?? string.Empty,
    CouponMasterCollectionName = builder.Configuration["MongoDbSettings:CouponMasterCollectionName"]
        ?? builder.Configuration["MongoDb:CouponMasterCollectionName"]
        ?? string.Empty
};

if (string.IsNullOrWhiteSpace(mongoSettings.ConnectionString))
{
    throw new InvalidOperationException("MongoDb:ConnectionString is required.");
}

if (string.IsNullOrWhiteSpace(mongoSettings.DatabaseName)
    || string.IsNullOrWhiteSpace(mongoSettings.OrderCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.OrderSequenceCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.OrderStatusCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.OrderSourceCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.OrderPaymentCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.ProductMasterCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.CategoryMasterCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.InventoryCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.CouponMasterCollectionName))
{
    throw new InvalidOperationException(
        "MongoDb:DatabaseName, MongoDb:OrderCollectionName, MongoDb:OrderSequenceCollectionName, MongoDb:OrderStatusCollectionName, MongoDb:OrderSourceCollectionName, MongoDb:OrderPaymentCollectionName, MongoDb:ProductMasterCollectionName, MongoDb:CategoryMasterCollectionName, MongoDb:InventoryCollectionName, and MongoDb:CouponMasterCollectionName are required.");
}

builder.Services.AddSingleton(mongoSettings);
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoSettings.ConnectionString));
builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<Order>(mongoSettings.OrderCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "orderSequences",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<BsonDocument>(mongoSettings.OrderSequenceCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "orderStatuses",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<BsonDocument>(mongoSettings.OrderStatusCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "orderSources",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<BsonDocument>(mongoSettings.OrderSourceCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "paymentTypes",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<BsonDocument>(mongoSettings.OrderPaymentCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "productMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<BsonDocument>(mongoSettings.ProductMasterCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "categoryMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<BsonDocument>(mongoSettings.CategoryMasterCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "inventoryMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<BsonDocument>(mongoSettings.InventoryCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "couponMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<BsonDocument>(mongoSettings.CouponMasterCollectionName));
builder.Services.AddScoped<IOrderRepository, OrderRepository>();
builder.Services.AddScoped<IOrderManager, OrderManager>();

var app = builder.Build();


    app.UseSwagger();
    app.UseSwaggerUI(c=>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Order Management API V1");
        c.RoutePrefix = string.Empty; // Set Swagger UI at the app's root
    });


app.UseHttpsRedirection();
app.UseCors();
app.MapControllers();

app.Run();
