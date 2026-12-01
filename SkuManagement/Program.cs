using MongoDB.Driver;
using SkuManagement.Interfaces;
using SkuManagement.Managers;
using SkuManagement.Models;
using SkuManagement.Repositories;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddControllers();

var mongoConnectionString = builder.Configuration["MongoDb:ConnectionString"]
    ?? throw new InvalidOperationException("MongoDb:ConnectionString is required.");
var mongoDatabaseName = builder.Configuration["MongoDb:DatabaseName"]
    ?? throw new InvalidOperationException("MongoDb:DatabaseName is required.");
var productSkuCollectionName = builder.Configuration["MongoDb:ProductSkuCollectionName"]
    ?? "product_master";

builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConnectionString));
builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoClient>()
        .GetDatabase(mongoDatabaseName)
        .GetCollection<ProductSku>(productSkuCollectionName));
builder.Services.AddScoped<IProductSkuRepository, ProductSkuRepository>();
builder.Services.AddScoped<IProductSkuManager, ProductSkuManager>();

var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    var productSkuRepository = scope.ServiceProvider.GetRequiredService<IProductSkuRepository>();
    await productSkuRepository.InitializeAsync();
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.MapControllers();

app.Run();
