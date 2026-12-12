using MongoDB.Driver;
using ProcureManagement.Managers;
using ProcureManagement.Models;
using ProcureManagement.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.OpenApiInfo
    {
        Title = "Procurement Management API",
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
    ProductMasterCollectionName = builder.Configuration["MongoDbSettings:ProductMasterCollectionName"]
        ?? builder.Configuration["MongoDb:ProductMasterCollectionName"]
        ?? string.Empty,
    ProcessMasterCollectionName = builder.Configuration["MongoDbSettings:ProcessMasterCollectionName"]
        ?? builder.Configuration["MongoDb:ProcessMasterCollectionName"]
        ?? string.Empty,
    CategoryMasterCollectionName = builder.Configuration["MongoDbSettings:CategoryMasterCollectionName"]
        ?? builder.Configuration["MongoDb:CategoryMasterCollectionName"]
        ?? string.Empty,
    ManufacturerSupplierMasterCollectionName = builder.Configuration["MongoDbSettings:ManufacturerSupplierMasterCollectionName"]
        ?? builder.Configuration["MongoDb:ManufacturerSupplierMasterCollectionName"]
        ?? string.Empty,
    ProcurementStatusCollectionName = builder.Configuration["MongoDbSettings:ProcurementStatusCollectionName"]
        ?? builder.Configuration["MongoDb:ProcurementStatusCollectionName"]
        ?? string.Empty,
    ProcurementMasterCollectionName = builder.Configuration["MongoDbSettings:ProcurementMasterCollectionName"]
        ?? builder.Configuration["MongoDb:ProcurementMasterCollectionName"]
        ?? string.Empty
};

if (string.IsNullOrWhiteSpace(mongoSettings.ConnectionString))
{
    throw new InvalidOperationException("MongoDb:ConnectionString is required.");
}

if (string.IsNullOrWhiteSpace(mongoSettings.DatabaseName)
    || string.IsNullOrWhiteSpace(mongoSettings.ProductMasterCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.ProcessMasterCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.CategoryMasterCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.ManufacturerSupplierMasterCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.ProcurementStatusCollectionName)
    || string.IsNullOrWhiteSpace(mongoSettings.ProcurementMasterCollectionName))
{
    throw new InvalidOperationException(
        "MongoDb:DatabaseName, MongoDb:ProductMasterCollectionName, MongoDb:ProcessMasterCollectionName, MongoDb:CategoryMasterCollectionName, MongoDb:ManufacturerSupplierMasterCollectionName, MongoDb:ProcurementStatusCollectionName, and MongoDb:ProcurementMasterCollectionName are required.");
}

builder.Services.AddSingleton(mongoSettings);
builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoSettings.ConnectionString));
builder.Services.AddSingleton(serviceProvider =>
    serviceProvider.GetRequiredService<IMongoClient>().GetDatabase(mongoSettings.DatabaseName));
builder.Services.AddScoped<IProductMasterRepository, ProductMasterRepository>();
builder.Services.AddScoped<IProductMasterManager, ProductMasterManager>();
builder.Services.AddScoped<IProcurementRepository, ProcurementRepository>();
builder.Services.AddScoped<IProcurementManager, ProcurementManager>();
builder.Services.AddScoped<ISupplierMasterRepository, SupplierMasterRepository>();
builder.Services.AddScoped<ISupplierMasterManager, SupplierMasterManager>();

var app = builder.Build();


    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Procurement Management API V1");
        c.RoutePrefix = string.Empty;
    });

app.UseRouting();
app.UseCors();
app.UseHttpsRedirection();
app.MapControllers();

app.Run();
