namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Api.Filters;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IAuditService _auditService;

    public ProductsController(
        ApplicationDbContext context, 
        ICurrentTenantService tenantService,
        IAuditService auditService)
    {
        _context = context;
        _tenantService = tenantService;
        _auditService = auditService;
    }

    /// <summary>
    /// Get all products for the current tenant
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductResponse>>> GetProducts()
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var products = await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Select(p => new ProductResponse(
                p.Id,
                p.TenantId,
                p.Name,
                p.Description,
                p.CategoryId,
                p.Category.Name,
                p.CreatedAt,
                p.Variants.Select(v => new ProductVariantResponse(
                    v.Id,
                    v.ProductId,
                    v.VariantName,
                    v.Barcode,
                    v.SKU,
                    v.CostPrice,
                    v.SellingPrice,
                    v.CreatedAt)).ToList()))
            .ToListAsync();

        return Ok(products);
    }

    /// <summary>
    /// Get a specific product by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductResponse>> GetProduct(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var product = await _context.Products
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
            return NotFound();

        return Ok(new ProductResponse(
            product.Id,
            product.TenantId,
            product.Name,
            product.Description,
            product.CategoryId,
            product.Category.Name,
            product.CreatedAt,
            product.Variants.Select(v => new ProductVariantResponse(
                v.Id,
                v.ProductId,
                v.VariantName,
                v.Barcode,
                v.SKU,
                v.CostPrice,
                v.SellingPrice,
                v.CreatedAt)).ToList()));
    }

    /// <summary>
    /// Create a new product with optional variants
    /// </summary>
    [HttpPost]
    [CheckLimit(LimitType.Product)]
    public async Task<ActionResult<ProductResponse>> CreateProduct(CreateProductRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        // Verify category exists for this tenant
        var categoryExists = await _context.Categories.AnyAsync(c => c.Id == request.CategoryId);
        if (!categoryExists)
            return BadRequest("Invalid category ID");

        var product = new Product
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantService.TenantId.Value,
            Name = request.Name,
            Description = request.Description,
            CategoryId = request.CategoryId,
            CreatedAt = DateTime.UtcNow
        };

        // Add variants if provided
        if (request.Variants != null && request.Variants.Any())
        {
            foreach (var variantRequest in request.Variants)
            {
                product.Variants.Add(new ProductVariant
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantService.TenantId.Value,
                    ProductId = product.Id,
                    VariantName = variantRequest.VariantName,
                    Barcode = variantRequest.Barcode,
                    SKU = variantRequest.SKU,
                    CostPrice = variantRequest.CostPrice,
                    SellingPrice = variantRequest.SellingPrice,
                    CreatedAt = DateTime.UtcNow
                });
            }
        }

        _context.Products.Add(product);
        await _context.SaveChangesAsync();

        // Audit log
        await _auditService.LogCreateAsync(product, $"Product '{product.Name}' created with {product.Variants.Count} variant(s)");

        var category = await _context.Categories.FindAsync(request.CategoryId);

        return CreatedAtAction(
            nameof(GetProduct),
            new { id = product.Id },
            new ProductResponse(
                product.Id,
                product.TenantId,
                product.Name,
                product.Description,
                product.CategoryId,
                category?.Name,
                product.CreatedAt,
                product.Variants.Select(v => new ProductVariantResponse(
                    v.Id,
                    v.ProductId,
                    v.VariantName,
                    v.Barcode,
                    v.SKU,
                    v.CostPrice,
                    v.SellingPrice,
                    v.CreatedAt)).ToList()));
    }

    /// <summary>
    /// Update an existing product
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateProduct(Guid id, UpdateProductRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var product = await _context.Products.FindAsync(id);
        if (product == null)
            return NotFound();

        // Verify category exists
        var categoryExists = await _context.Categories.AnyAsync(c => c.Id == request.CategoryId);
        if (!categoryExists)
            return BadRequest("Invalid category ID");

        // Store old values for audit
        var oldValues = new { Name = product.Name, Description = product.Description, CategoryId = product.CategoryId };

        product.Name = request.Name;
        product.Description = request.Description;
        product.CategoryId = request.CategoryId;

        await _context.SaveChangesAsync();

        // Audit log
        var newValues = new { Name = product.Name, Description = product.Description, CategoryId = product.CategoryId };
        await _auditService.LogActionAsync("Update", "Product", product.Id, 
            $"Product updated: Name '{oldValues.Name}' -> '{product.Name}'", 
            oldValues, newValues);

        return NoContent();
    }

    /// <summary>
    /// Delete a product
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteProduct(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var product = await _context.Products
            .Include(p => p.Variants)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product == null)
            return NotFound();

        // Audit log before deletion
        await _auditService.LogDeleteAsync(product, $"Product '{product.Name}' deleted with {product.Variants.Count} variant(s)");

        _context.Products.Remove(product);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Add a variant to an existing product
    /// </summary>
    [HttpPost("{productId:guid}/variants")]
    public async Task<ActionResult<ProductVariantResponse>> AddVariant(Guid productId, CreateProductVariantRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var product = await _context.Products.FindAsync(productId);
        if (product == null)
            return NotFound("Product not found");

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
            nameof(GetProduct),
            new { id = productId },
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
    /// Update a product variant
    /// </summary>
    [HttpPut("{productId:guid}/variants/{variantId:guid}")]
    public async Task<IActionResult> UpdateVariant(Guid productId, Guid variantId, UpdateProductVariantRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var variant = await _context.ProductVariants
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == variantId && v.ProductId == productId);

        if (variant == null)
            return NotFound();

        // Track old values for audit
        var oldCostPrice = variant.CostPrice;
        var oldSellingPrice = variant.SellingPrice;
        var productName = $"{variant.Product?.Name} - {variant.VariantName}";

        variant.VariantName = request.VariantName;
        variant.Barcode = request.Barcode;
        variant.SKU = request.SKU;
        variant.CostPrice = request.CostPrice;
        variant.SellingPrice = request.SellingPrice;

        await _context.SaveChangesAsync();

        // Log price changes specifically (selling price is most important for audit)
        if (oldSellingPrice != request.SellingPrice)
        {
            await _auditService.LogPriceChangeAsync(
                variant.Id,
                productName,
                oldSellingPrice,
                request.SellingPrice);
        }
        
        // Log general update if any other fields changed
        if (oldCostPrice != request.CostPrice || oldSellingPrice != request.SellingPrice)
        {
            await _auditService.LogActionAsync("PriceChange", "ProductVariant", variant.Id,
                $"Prices updated for '{productName}': Cost {oldCostPrice} -> {request.CostPrice}, Selling {oldSellingPrice} -> {request.SellingPrice}",
                new { CostPrice = oldCostPrice, SellingPrice = oldSellingPrice },
                new { CostPrice = request.CostPrice, SellingPrice = request.SellingPrice });
        }
        else
        {
            await _auditService.LogActionAsync("Update", "ProductVariant", variant.Id,
                $"Variant '{variant.VariantName}' updated");
        }

        return NoContent();
    }

    /// <summary>
    /// Delete a product variant
    /// </summary>
    [HttpDelete("{productId:guid}/variants/{variantId:guid}")]
    public async Task<IActionResult> DeleteVariant(Guid productId, Guid variantId)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var variant = await _context.ProductVariants
            .FirstOrDefaultAsync(v => v.Id == variantId && v.ProductId == productId);

        if (variant == null)
            return NotFound();

        _context.ProductVariants.Remove(variant);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
