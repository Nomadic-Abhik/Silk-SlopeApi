using InventoryManagement.Managers.Interfaces;
using InventoryManagement.Models;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.IO;

namespace InventoryManagement.Controllers;

public class InventoryListRequest
{
    public string CurrentState { get; set; } = string.Empty;
    public string ProductCode { get; set; } = string.Empty;
}

[ApiController]
[Route("api/InventoryMaster")]
public class InventoryMasterController : ControllerBase
{
    private readonly IInventoryManager _inventoryManager;

    public InventoryMasterController(IInventoryManager inventoryManager)
    {
        _inventoryManager = inventoryManager;
    }
    
    [HttpPost("add-inventory")]
    public async Task<ActionResult<Inventory>> AddInventory([FromBody] Inventory inventory)
    {
        var batchMrpError = await _inventoryManager.ValidateBatchMrpAsync(
            inventory.ProductCode,
            inventory.BatchNumber,
            inventory.Mrp);

        if (batchMrpError is not null)
        {
            return Conflict(batchMrpError);
        }
        //created

        var created = await _inventoryManager.UpsertAsync(inventory);
        return StatusCode(StatusCodes.Status201Created, created); 
    }

    [HttpGet("inventory-list")]
    public async Task<IActionResult> GetInventoryList(
        [FromQuery] string currentState,
        [FromQuery] string productCode)
    {
        return await GetInventoryListAsync(currentState, productCode);
    }

    [HttpPost("inventory-list")]
    public async Task<IActionResult> GetInventoryListByPost(
        [FromBody] InventoryListRequest request)
    {
        return await GetInventoryListAsync(request.CurrentState, request.ProductCode);
    }

    private async Task<IActionResult> GetInventoryListAsync(
        string currentState,
        string productCode)
    {
        if (string.IsNullOrWhiteSpace(currentState))
        {
            return BadRequest("Current state is required.");
        }

        if (!currentState.Equals("Active", StringComparison.OrdinalIgnoreCase)
            && !currentState.Equals("Past", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest("Current state must be either Active or Past.");
        }

        if (string.IsNullOrWhiteSpace(productCode))
        {
            return BadRequest("Product code is required.");
        }

        var inventories = await _inventoryManager.GetInventoryListAsync(
            currentState,
            productCode.Trim());

        var json = new BsonArray(inventories).ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }
}
