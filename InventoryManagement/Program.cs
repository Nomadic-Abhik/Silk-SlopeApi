using InventoryManagement.Managers;
using InventoryManagement.Managers.Interfaces;
using InventoryManagement.Repositories;
using InventoryManagement.Repositories.Interfaces;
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

var mongoConnectionString = builder.Configuration["MongoDb:ConnectionString"]
    ?? throw new InvalidOperationException("MongoDb:ConnectionString is required.");
var mongoDatabaseName = builder.Configuration["MongoDb:DatabaseName"]
    ?? throw new InvalidOperationException("MongoDb:DatabaseName is required.");
var inventoryCollectionName = builder.Configuration["MongoDb:InventoryCollectionName"]
    ?? "inventory_master";
var procurementCollectionName = builder.Configuration["MongoDb:ProcurementCollectionName"]
    ?? "Procurement_Master";
var productMasterCollectionName = builder.Configuration["MongoDb:ProductMasterCollectionName"]
    ?? "product_master";

builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnectionString));
builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<InventoryManagement.Models.Inventory>(inventoryCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<MongoDB.Bson.BsonDocument>>(
    "procurementMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<MongoDB.Bson.BsonDocument>(procurementCollectionName));
builder.Services.AddKeyedSingleton<IMongoCollection<MongoDB.Bson.BsonDocument>>(
    "productMaster",
    (serviceProvider, _) => serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<MongoDB.Bson.BsonDocument>(productMasterCollectionName));
builder.Services.AddScoped<IInventoryRepository, InventoryRepository>();
builder.Services.AddScoped<IInventoryManager, InventoryManager>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c=>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "My API V1");
        c.RoutePrefix = string.Empty; // Set Swagger UI at the app's root
    });
}

app.UseCors();
app.UseHttpsRedirection();
app.MapControllers();

app.Run();
