using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using ProcureManagement.Managers;

namespace ProcureManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductMasterController : ControllerBase
{
    private readonly IProductMasterManager _productMasterManager;

    public ProductMasterController(IProductMasterManager productMasterManager)
    {
        _productMasterManager = productMasterManager;
    }

    [HttpGet("{productCode}")]
    public async Task<IActionResult> GetAllProductByCode(string productCode)
    {
        if (string.IsNullOrWhiteSpace(productCode))
        {
            return BadRequest("Product code is required.");
        }

        var products = await _productMasterManager.GetAllProductByCodeAsync(productCode);
        var json = new BsonArray(products).ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }

    [HttpGet("procurement/products")]
    public async Task<IActionResult> GetAllProductCodesAndNames()
    {
        var products = await _productMasterManager.GetAllProductCodesAndNamesAsync();
        var json = new BsonArray(products).ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }

    [HttpGet("procurement-status")]
    public async Task<IActionResult> GetAllProcurementStatuses()
    {
        var statuses = await _productMasterManager.GetAllProcurementStatusesAsync();
        var json = new BsonArray(statuses).ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }
}
