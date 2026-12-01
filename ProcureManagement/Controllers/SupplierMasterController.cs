using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using ProcureManagement.Managers;

namespace ProcureManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SupplierMasterController : ControllerBase
{
    private readonly ISupplierMasterManager _supplierMasterManager;

    public SupplierMasterController(ISupplierMasterManager supplierMasterManager)
    {
        _supplierMasterManager = supplierMasterManager;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var suppliers = await _supplierMasterManager.GetAllAsync();
        var json = new BsonArray(suppliers).ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }
}
