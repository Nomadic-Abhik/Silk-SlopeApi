using InventoryManagement.Managers;
using InventoryManagement.Managers.Interfaces;
using InventoryManagement.Repositories;
using InventoryManagement.Repositories.Interfaces;
using InventoryManagement.Models;
using MongoDB.Driver;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo 
    { 
        Title = "My API", 
        Version = "v1" 
    });
});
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
    InventoryCollectionName = builder.Configuration["MongoDbSettings:InventoryCollectionName"]
        ?? builder.Configuration["MongoDb:InventoryCollectionName"]
        ?? string.Empty,
    ProcurementCollectionName = builder.Configuration["MongoDbSettings:ProcurementCollectionName"]
        ?? builder.Configuration["MongoDb:ProcurementCollectionName"]
        ?? string.Empty,
    ProductMasterCollectionName = builder.Configuration["MongoDbSettings:ProductMasterCollectionName"]
        ?? builder.Configuration["MongoDb:ProductMasterCollectionName"]
        ?? string.Empty
};

if (string.IsNullOrWhiteSpace(mongoSettings.ConnectionString))
{
    throw new InvalidOperationException("MongoDb:ConnectionString is required.");
}

if (string.IsNullOrWhiteSpace(mongoSettings.DatabaseName)
    || string.IsNullOrWhiteSpace(mongoSettings.InventoryCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.ProcurementCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.ProductMasterCollectionName))
{
    throw new InvalidOperationException(
        "MongoDb:DatabaseName, MongoDb:InventoryCollectionName, MongoDb:ProcurementCollectionName, and MongoDb:ProductMasterCollectionName are required.");
}

builder.Services.AddSingleton(mongoSettings);
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoSettings.ConnectionString));
builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<InventoryManagement.Models.Inventory>(mongoSettings.InventoryCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<MongoDB.Bson.BsonDocument>>(
    "procurementMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<MongoDB.Bson.BsonDocument>(mongoSettings.ProcurementCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<MongoDB.Bson.BsonDocument>>(
    "productMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoSettings.DatabaseName)
        .GetCollection<MongoDB.Bson.BsonDocument>(mongoSettings.ProductMasterCollectionName));
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<IInventoryManager, InventoryManager>();

var app = builder.Build();


    app.UseSwagger();
    app.UseSwaggerUI(c=>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API V1");
        c.RoutePrefix = string.Empty; // Set Swagger UI at the app's root
    });


app.UseCors();
app.UseHttpsRedirection();
app.MapControllers();

app.Run();
