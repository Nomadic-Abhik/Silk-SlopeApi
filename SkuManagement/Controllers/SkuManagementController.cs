using Microsoft.AspNetCore.Mvc;
using SkuManagement.Models;
using SkuManagement.Interfaces;

namespace SkuManagement.Controllers;

[ApiController]
[Route("api/[controller]")]
public class SkuManagementController : ControllerBase
{
    private readonly IProductSkuManager _productSkuManager;

    public SkuManagementController(IProductSkuManager productSkuManager)
    {
        _productSkuManager = productSkuManager;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProductSku>>> GetAll()
    {
        var productSkus = await _productSkuManager.GetAllAsync();
        return Ok(productSkus);
    }

    [HttpGet("{productCode}")]
    public async Task<ActionResult<ProductSku>> GetByProductCode(string productCode)
    {
        var productSku = await _productSkuManager.GetByProductCodeAsync(productCode);
        return productSku is null ? NotFound() : Ok(productSku);
    }

    [HttpPost]
    [Route("create-product-sku")]
    public async Task<ActionResult<ProductSku>> Create(ProductSku productSku)
    {
        var created = await _productSkuManager.CreateAsync(productSku);
        if (!created)
        {
            return Conflict($"A SKU with product code '{productSku.ProductCode}' already exists.");
        }

        return CreatedAtAction(
            nameof(GetByProductCode),
            new { productCode = productSku.ProductCode },
            productSku);
    }

    [HttpPut("{productCode}")]
    public async Task<IActionResult> Update(string productCode, ProductSku productSku)
    {
        if (!string.Equals(productCode, productSku.ProductCode, StringComparison.Ordinal))
        {
            return BadRequest("The product code in the route must match the product code in the request body.");
        }

        var updated = await _productSkuManager.UpdateAsync(productSku);
        return updated ? NoContent() : NotFound();
    }

    [HttpDelete("{productCode}")]
    public async Task<IActionResult> Delete(string productCode)
    {
        var deleted = await _productSkuManager.DeleteAsync(productCode);
        return deleted ? NoContent() : NotFound();
    }
}