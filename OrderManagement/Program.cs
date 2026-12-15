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

var mongoConnectionString = builder.Configuration["MongoDbSettings:ConnectionString"]
        ?? builder.Configuration["MongoDb:ConnectionString"]
        ?? string.Empty;
var mongoDatabaseName = builder.Configuration["MongoDb:DatabaseName"]
    ?? throw new InvalidOperationException("MongoDb:DatabaseName is required.");
var orderCollectionName = builder.Configuration["MongoDb:OrderCollectionName"]
    ?? "order_master";
var orderSequenceCollectionName = builder.Configuration["MongoDb:OrderSequenceCollectionName"]
    ?? "order_sequence";
var orderStatusCollectionName = builder.Configuration["MongoDb:OrderStatusCollectionName"]
    ?? "order_status";
var orderSourceCollectionName = builder.Configuration["MongoDb:OrderSourceCollectionName"]
    ?? "order_source";
var orderPaymentCollectionName = builder.Configuration["MongoDb:OrderPaymentCollectionName"]
    ?? builder.Configuration["MongoDb:PaymentTypeCollectionName"]
    ?? "order_payment";
var productMasterCollectionName = builder.Configuration["MongoDb:ProductMasterCollectionName"]
    ?? "product_master";
var categoryMasterCollectionName = builder.Configuration["MongoDb:CategoryMasterCollectionName"]
    ?? "category_master";
var inventoryMasterCollectionName = builder.Configuration["MongoDb:InventoryCollectionName"]
    ?? "inventory_master";
var couponMasterCollectionName = builder.Configuration["MongoDb:CouponMasterCollectionName"]
    ?? "coupon_master";

builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnectionString));
builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<Order>(orderCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "orderSequences",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<BsonDocument>(orderSequenceCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "orderStatuses",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<BsonDocument>(orderStatusCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "orderSources",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<BsonDocument>(orderSourceCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "paymentTypes",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<BsonDocument>(orderPaymentCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "productMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<BsonDocument>(productMasterCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "categoryMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<BsonDocument>(categoryMasterCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "inventoryMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<BsonDocument>(inventoryMasterCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<BsonDocument>>(
    "couponMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<BsonDocument>(couponMasterCollectionName));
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
