namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
public class ProductVariantsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public ProductVariantsController(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    /// <summary>
    /// Get all product variants for the current tenant
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductVariantResponse>>> GetVariants()
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var variants = await _context.ProductVariants
            .Include(v => v.Product)
            .Select(v => new ProductVariantResponse(
                v.Id,
                v.ProductId,
                v.VariantName,
                v.Barcode,
                v.SKU,
                v.CostPrice,
                v.SellingPrice,
                v.CreatedAt))
            .ToListAsync();

        return Ok(variants);
    }

    /// <summary>
    /// Get a specific variant by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductVariantResponse>> GetVariant(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var variant = await _context.ProductVariants.FindAsync(id);

        if (variant == null)
            return NotFound();

        return Ok(new ProductVariantResponse(
            variant.Id,
            variant.ProductId,
            variant.VariantName,
            variant.Barcode,
            variant.SKU,
            variant.CostPrice,
            variant.SellingPrice,
            variant.CreatedAt));
    }

    /// <summary>
    /// Search variants by barcode
    /// </summary>
    [HttpGet("barcode/{barcode}")]
    public async Task<ActionResult<ProductVariantResponse>> GetVariantByBarcode(string barcode)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var variant = await _context.ProductVariants
            .FirstOrDefaultAsync(v => v.Barcode == barcode);

        if (variant == null)
            return NotFound();

        return Ok(new ProductVariantResponse(
            variant.Id,
            variant.ProductId,
            variant.VariantName,
            variant.Barcode,
            variant.SKU,
            variant.CostPrice,
            variant.SellingPrice,
            variant.CreatedAt));
    }

    /// <summary>
    /// Search variants by SKU
    /// </summary>
    [HttpGet("sku/{sku}")]
    public async Task<ActionResult<ProductVariantResponse>> GetVariantBySku(string sku)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var variant = await _context.ProductVariants
            .FirstOrDefaultAsync(v => v.SKU == sku);

        if (variant == null)
            return NotFound();

        return Ok(new ProductVariantResponse(
            variant.Id,
            variant.ProductId,
            variant.VariantName,
            variant.Barcode,
            variant.SKU,
            variant.CostPrice,
            variant.SellingPrice,
            variant.CreatedAt));
    }

    /// <summary>
    /// Create a new variant for a product
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<ProductVariantResponse>> CreateVariant(
        [FromQuery] Guid productId,
        CreateProductVariantRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var product = await _context.Products.FindAsync(productId);
        if (product == null)
            return BadRequest("Invalid product ID");

        var variant = new ProductVariant
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantService.TenantId.Value,
            ProductId = productId,
            VariantName = request.VariantName,
            Barcode = request.Barcode,
            SKU = request.SKU,
            CostPrice = request.CostPrice,
            SellingPrice = request.SellingPrice,
            CreatedAt = DateTime.UtcNow
        };

        _context.ProductVariants.Add(variant);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetVariant),
            new { id = variant.Id },
            new ProductVariantResponse(
                variant.Id,
                variant.ProductId,
                variant.VariantName,
                variant.Barcode,
                variant.SKU,
                variant.CostPrice,
                variant.SellingPrice,
                variant.CreatedAt));
    }

    /// <summary>
    /// Update an existing variant
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateVariant(Guid id, UpdateProductVariantRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var variant = await _context.ProductVariants.FindAsync(id);
        if (variant == null)
            return NotFound();

        variant.VariantName = request.VariantName;
        variant.Barcode = request.Barcode;
        variant.SKU = request.SKU;
        variant.CostPrice = request.CostPrice;
        variant.SellingPrice = request.SellingPrice;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Delete a variant
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteVariant(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var variant = await _context.ProductVariants
            .Include(v => v.Stocks)
            .Include(v => v.OrderItems)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (variant == null)
            return NotFound();

        if (variant.Stocks.Any() || variant.OrderItems.Any())
            return BadRequest("Cannot delete variant with existing stock or order items");

        _context.ProductVariants.Remove(variant);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
