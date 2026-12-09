using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Bson.IO;
using ProcureManagement.Managers;
using ProcureManagement.Models;

namespace ProcureManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProcurementMasterController : ControllerBase
{
    private const int DefaultPageSize = 20;
    private const int MaximumPageSize = 100;

    private static readonly HashSet<string> EditableProcurementFields = new(StringComparer.Ordinal)
    {
        "invoiceNo",
        "status",
        "price",
        "deliveryCharge",
        "tax",
        "misc",
        "productQty",
        "deliveryDate"
    };

    private static readonly HashSet<string> CreatableProcurementFields = new(StringComparer.Ordinal)
    {
        "supplierName",
        "productCode",
        "categoryCode",
        "processCode",
        "productWeight",
        "productQty",
        "invoiceNo",
        "status",
        "price",
        "deliveryCharge",
        "tax",
        "misc",
        "orderDate",
        "deliveryDate",
        "inventoryRef"
    };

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
    public async Task<IActionResult> GetProcurementOrdersByCurrentState(
        [FromQuery] string currentState,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = DefaultPageSize)
    {
        if (string.IsNullOrWhiteSpace(currentState))
        {
            return BadRequest("Current state is required.");
        }

        if (page < 1)
        {
            return BadRequest("Page must be greater than or equal to 1.");
        }

        if (pageSize < 1 || pageSize > MaximumPageSize)
        {
            return BadRequest($"Page size must be between 1 and {MaximumPageSize}.");
        }

        PagedProcurementOrders products;

        if (currentState.Equals("Active", StringComparison.OrdinalIgnoreCase))
        {
            products = await _procurementManager.GetActiveProcurementRequestsAsync(page, pageSize);
        }
        else if (currentState.Equals("Past", StringComparison.OrdinalIgnoreCase))
        {
            products = await _procurementManager.GetPastProcurementRequestsAsync(page, pageSize);
        }
        else
        {
            return BadRequest("Current state must be either Active or Past.");
        }

        var response = new BsonDocument
        {
            { "items", new BsonArray(products.Items) },
            { "page", products.Page },
            { "pageSize", products.PageSize },
            { "totalCount", products.TotalCount },
            { "totalPages", products.TotalPages }
        };
        var json = response.ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return Content(json, "application/json");
    }

    [HttpPost("procurement-orders")]
    public async Task<IActionResult> AddProcurement([FromBody] JsonElement procurement)
    {
        if (procurement.ValueKind != JsonValueKind.Object)
        {
            return BadRequest("Procurement must be a JSON object.");
        }

        BsonDocument procurementDocument;
        try
        {
            procurementDocument = BsonDocument.Parse(procurement.GetRawText());
        }
        catch (FormatException)
        {
            return BadRequest("Procurement must be a valid MongoDB document.");
        }

        procurementDocument.Remove("_id");

        var invalidField = procurementDocument.Names.FirstOrDefault(
            field => !CreatableProcurementFields.Contains(field));
        if (invalidField is not null)
        {
            return BadRequest($"Field '{invalidField}' is not valid for a new procurement.");
        }

        if (procurementDocument.ElementCount == 0)
        {
            return BadRequest("At least one procurement field is required.");
        }

        var statusValidationError = await ValidateAndNormalizeStatusAsync(procurementDocument);
        if (statusValidationError is not null)
        {
            return BadRequest(statusValidationError);
        }

        var createdProcurement = await _procurementManager.AddProcurementAsync(procurementDocument);
        var json = createdProcurement.ToJson(new JsonWriterSettings
        {
            OutputMode = JsonOutputMode.RelaxedExtendedJson
        });

        return new ContentResult
        {
            Content = json,
            ContentType = "application/json",
            StatusCode = StatusCodes.Status201Created
        };
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> UpdateProcurementById(string id, [FromBody] JsonElement procurement)
    {
        if (!ObjectId.TryParse(id, out _))
        {
            return BadRequest("Procurement id must be a valid MongoDB ObjectId.");
        }

        if (procurement.ValueKind != JsonValueKind.Object)
        {
            return BadRequest("Procurement must be a JSON object.");
        }

        BsonDocument procurementDocument;
        try
        {
            procurementDocument = BsonDocument.Parse(procurement.GetRawText());
        }
        catch (FormatException)
        {
            return BadRequest("Procurement must be a valid MongoDB document.");
        }

        var normalizedProcurement = new BsonDocument();
        foreach (var field in procurementDocument)
        {
            var editableField = EditableProcurementFields.FirstOrDefault(
                allowedField => string.Equals(
                    allowedField,
                    field.Name,
                    StringComparison.OrdinalIgnoreCase));
            if (editableField is null)
            {
                return BadRequest($"Field '{field.Name}' cannot be updated.");
            }

            if (normalizedProcurement.Contains(editableField))
            {
                return BadRequest($"Field '{field.Name}' duplicates another procurement field.");
            }

            normalizedProcurement.Add(editableField, field.Value);
        }

        if (normalizedProcurement.ElementCount == 0)
        {
            return BadRequest("At least one editable procurement field is required.");
        }

        var statusValidationError = await ValidateAndNormalizeStatusAsync(normalizedProcurement);
        if (statusValidationError is not null)
        {
            return BadRequest(statusValidationError);
        }

        var updated = await _procurementManager.UpdateProcurementByIdAsync(id, normalizedProcurement);
        return updated ? NoContent() : NotFound();
    }

    private async Task<string?> ValidateAndNormalizeStatusAsync(BsonDocument procurement)
    {
        if (!procurement.TryGetValue("status", out var requestedStatus))
        {
            return null;
        }

        if (!requestedStatus.IsString)
        {
            return "Procurement status must be a string.";
        }

        var requestedStatusName = requestedStatus.AsString.Trim();
        var normalizedRequestedStatus = NormalizeStatus(requestedStatusName);
        var statuses = await _procurementManager.GetAllProcurementStatusesAsync();
        var matchingStatus = statuses
            .Where(status => status.TryGetValue("status", out var value) && value.IsString)
            .Select(status => status["status"].AsString)
            .FirstOrDefault(status => string.Equals(
                NormalizeStatus(status),
                normalizedRequestedStatus,
                StringComparison.OrdinalIgnoreCase));

        if (matchingStatus is null)
        {
            return $"'{requestedStatusName}' is not a valid procurement status.";
        }

        procurement["status"] = matchingStatus;
        return null;
    }

    private static string NormalizeStatus(string status)
    {
        return status.Trim().Replace("&", "and", StringComparison.Ordinal);
    }
}