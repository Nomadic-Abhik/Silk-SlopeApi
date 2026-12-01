using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using ProcureManagement.Managers;

namespace ProcureManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProcurementMasterController : ControllerBase
{
     private readonly IProcurementManager _procurementManager;

     public ProcurementMasterController(IProcurementManager procurementManager)
     {
         _procurementManager = procurementManager;
     }

     [HttpGet()]
    public async Task<IActionResult> GetProcurementOrdersByCurrentState(string currentState)
    {
        if (string.IsNullOrWhiteSpace(currentState))
        {
            return BadRequest("Current state is required.");
        }

        var products = await _procurementManager.GetActiveProcurementRequestsAsync();
        var json = new BsonArray(products).ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }
}