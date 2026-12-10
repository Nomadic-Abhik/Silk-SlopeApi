using InventoryManagement.Managers.Interfaces;
using InventoryManagement.Models;
using Microsoft.AspNetCore.Mvc;

namespace InventoryManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InventoryManagementController : ControllerBase
{
    private readonly IInventoryManager _inventoryManager;

    public InventoryManagementController(IInventoryManager inventoryManager)
    {
        _inventoryManager = inventoryManager;
    }

    [HttpPost("add-inventory")]
    public async Task<ActionResult<Inventory>> AddInventory([FromBody] Inventory inventory)
    {
        var created = await _inventoryManager.UpsertAsync(inventory);
        return StatusCode(StatusCodes.Status201Created, created); 
    }
}
