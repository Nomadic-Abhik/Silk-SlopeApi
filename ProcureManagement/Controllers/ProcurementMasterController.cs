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

    [HttpGet("procurement-status")]
    public async Task<IActionResult> GetAllProcurementStatuses()
    {
        var statuses = await _procurementManager.GetAllProcurementStatusesAsync();
        var json = new BsonArray(statuses).ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }

    [HttpGet("procurement-orders")]
    public async Task<IActionResult> GetProcurementOrdersByCurrentState([FromQuery] string currentState)
    {
        if (string.IsNullOrWhiteSpace(currentState))
        {
            return BadRequest("Current state is required.");
        }

        IReadOnlyList<BsonDocument> products;

        if (currentState.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            products = await _procurementManager.GetActiveProcurementRequestsAsync();
        }
        else if (currentState.Equals("Past", StringComparison.OrdinalIgnoreCase))
        {
            products = await _procurementManager.GetPastProcurementRequestsAsync();
        }
        else
        {
            return BadRequest("Current state must be either Active or Past.");
        }

        var json = new BsonArray(products).ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }
}