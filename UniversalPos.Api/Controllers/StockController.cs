namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Api.Filters;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "SuperAdmin,Admin,Manager,Cashier")]
public class StockController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IAuditService _auditService;

    public StockController(
        ApplicationDbContext context, 
        ICurrentTenantService tenantService,
        IAuditService auditService)
    {
        _context = context;
        _tenantService = tenantService;
        _auditService = auditService;
    }

    /// <summary>
    /// Get all stock records for the current tenant
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<StockResponse>>> GetAllStock()
    {
        if (_tenantService.TenantId == null)
            return BadRequest("Tenant context is required");

        var stocks = await _context.Stocks
            .Include(s => s.Branch)
            .Include(s => s.Variant)
                .ThenInclude(v => v.Product)
            .Select(s => new StockResponse(
                s.Id,
                s.TenantId,
                s.BranchId,
                s.Branch.Name,
                s.VariantId,
                s.Variant.VariantName,
                s.Variant.Product.Name,
                s.Quantity,
                s.CreatedAt))
            .ToListAsync();

        return Ok(stocks);
    }

    /// <summary>
    /// Get stock by branch
    /// </summary>
    [HttpGet("branch/{branchId:guid}")]
    public async Task<ActionResult<IEnumerable<StockResponse>>> GetStockByBranch(Guid branchId)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var stocks = await _context.Stocks
            .Include(s => s.Branch)
            .Include(s => s.Variant)
                .ThenInclude(v => v.Product)
            .Where(s => s.BranchId == branchId)
            .Select(s => new StockResponse(
                s.Id,
                s.TenantId,
                s.BranchId,
                s.Branch.Name,
                s.VariantId,
                s.Variant.VariantName,
                s.Variant.Product.Name,
                s.Quantity,
                s.CreatedAt))
            .ToListAsync();

        return Ok(stocks);
    }

    /// <summary>
    /// Get stock by variant across all branches
    /// </summary>
    [HttpGet("variant/{variantId:guid}")]
    public async Task<ActionResult<IEnumerable<StockResponse>>> GetStockByVariant(Guid variantId)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("Tenant context is required");

        var stocks = await _context.Stocks
            .Include(s => s.Branch)
            .Include(s => s.Variant)
                .ThenInclude(v => v.Product)
            .Where(s => s.VariantId == variantId)
            .Select(s => new StockResponse(
                s.Id,
                s.TenantId,
                s.BranchId,
                s.Branch.Name,
                s.VariantId,
                s.Variant.VariantName,
                s.Variant.Product.Name,
                s.Quantity,
                s.CreatedAt))
            .ToListAsync();

        return Ok(stocks);
    }

    /// <summary>
    /// Get variants that don't have stock in a specific branch (for stock initialization)
    /// </summary>
    [HttpGet("unstocked/branch/{branchId:guid}")]
    public async Task<ActionResult<IEnumerable<UnstockedVariantResponse>>> GetUnstockedVariants(Guid branchId)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("Tenant context is required");

        // Get all variants
        var allVariantIds = await _context.ProductVariants
            .Select(v => v.Id)
            .ToListAsync();

        // Get variants that already have stock in this branch
        var stockedVariantIds = await _context.Stocks
            .Where(s => s.BranchId == branchId)
            .Select(s => s.VariantId)
            .ToListAsync();

        // Get variants without stock
        var unstockedVariants = await _context.ProductVariants
            .Include(v => v.Product)
                .ThenInclude(p => p.Category)
            .Where(v => !stockedVariantIds.Contains(v.Id))
            .OrderBy(v => v.Product.Name)
            .ThenBy(v => v.VariantName)
            .Select(v => new UnstockedVariantResponse(
                v.Id,
                v.ProductId,
                v.Product.Name,
                v.VariantName,
                v.Product.Category.Name,
                v.Barcode,
                v.SKU,
                v.SellingPrice))
            .ToListAsync();

        return Ok(unstockedVariants);
    }

    /// <summary>
    /// Initialize stock for multiple variants in a branch (bulk creation)
    /// </summary>
    [HttpPost("bulk-initialize")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<IEnumerable<StockResponse>>> BulkInitializeStock(BulkInitializeStockRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("Tenant context is required");

        // Verify branch exists
        var branch = await _context.Branches.FindAsync(request.BranchId);
        if (branch == null)
            return BadRequest("Invalid branch ID");

        var results = new List<StockResponse>();

        foreach (var item in request.Items)
        {
            // Verify variant exists
            var variant = await _context.ProductVariants
                .Include(v => v.Product)
                .FirstOrDefaultAsync(v => v.Id == item.VariantId);
            
            if (variant == null) continue;

            // Check if stock already exists
            var existingStock = await _context.Stocks
                .FirstOrDefaultAsync(s => s.BranchId == request.BranchId && s.VariantId == item.VariantId);

            if (existingStock != null)
            {
                existingStock.Quantity = item.Quantity;
                results.Add(new StockResponse(
                    existingStock.Id,
                    existingStock.TenantId,
                    existingStock.BranchId,
                    branch.Name,
                    existingStock.VariantId,
                    variant.VariantName,
                    variant.Product.Name,
                    existingStock.Quantity,
                    existingStock.CreatedAt));
            }
            else
            {
                var stock = new Stock
                {
                    Id = Guid.NewGuid(),
                    TenantId = _tenantService.TenantId.Value,
                    BranchId = request.BranchId,
                    VariantId = item.VariantId,
                    Quantity = item.Quantity,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Stocks.Add(stock);
                results.Add(new StockResponse(
                    stock.Id,
                    stock.TenantId,
                    stock.BranchId,
                    branch.Name,
                    stock.VariantId,
                    variant.VariantName,
                    variant.Product.Name,
                    stock.Quantity,
                    stock.CreatedAt));
            }
        }

        await _context.SaveChangesAsync();
        return Ok(results);
    }

    /// <summary>
    /// Get a specific stock record
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StockResponse>> GetStock(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var stock = await _context.Stocks
            .Include(s => s.Branch)
            .Include(s => s.Variant)
                .ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (stock == null)
            return NotFound();

        return Ok(new StockResponse(
            stock.Id,
            stock.TenantId,
            stock.BranchId,
            stock.Branch.Name,
            stock.VariantId,
            stock.Variant.VariantName,
            stock.Variant.Product.Name,
            stock.Quantity,
            stock.CreatedAt));
    }

    /// <summary>
    /// Create or update stock for a branch/variant combination
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<StockResponse>> CreateOrUpdateStock(CreateStockRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        // Verify branch exists
        var branch = await _context.Branches.FindAsync(request.BranchId);
        if (branch == null)
            return BadRequest("Invalid branch ID");

        // Verify variant exists
        var variant = await _context.ProductVariants
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == request.VariantId);
        if (variant == null)
            return BadRequest("Invalid variant ID");

        // Check if stock already exists
        var existingStock = await _context.Stocks
            .FirstOrDefaultAsync(s => s.BranchId == request.BranchId && s.VariantId == request.VariantId);

        if (existingStock != null)
        {
            // Update existing stock
            existingStock.Quantity = request.Quantity;
            await _context.SaveChangesAsync();

            return Ok(new StockResponse(
                existingStock.Id,
                existingStock.TenantId,
                existingStock.BranchId,
                branch.Name,
                existingStock.VariantId,
                variant.VariantName,
                variant.Product.Name,
                existingStock.Quantity,
                existingStock.CreatedAt));
        }

        // Create new stock
        var stock = new Stock
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantService.TenantId.Value,
            BranchId = request.BranchId,
            VariantId = request.VariantId,
            Quantity = request.Quantity,
            CreatedAt = DateTime.UtcNow
        };

        _context.Stocks.Add(stock);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetStock),
            new { id = stock.Id },
            new StockResponse(
                stock.Id,
                stock.TenantId,
                stock.BranchId,
                branch.Name,
                stock.VariantId,
                variant.VariantName,
                variant.Product.Name,
                stock.Quantity,
                stock.CreatedAt));
    }

    /// <summary>
    /// Update stock quantity
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateStock(Guid id, UpdateStockRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var stock = await _context.Stocks.FindAsync(id);
        if (stock == null)
            return NotFound();

        stock.Quantity = request.Quantity;
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Adjust stock quantity (add or subtract)
    /// </summary>
    [HttpPatch("{id:guid}/adjust")]
    [RequireFeature(Feature.AdvancedInventory)]
    public async Task<ActionResult<StockResponse>> AdjustStock(Guid id, AdjustStockRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var stock = await _context.Stocks
            .Include(s => s.Branch)
            .Include(s => s.Variant)
                .ThenInclude(v => v.Product)
            .FirstOrDefaultAsync(s => s.Id == id);

        if (stock == null)
            return NotFound();

        // Track old quantity for audit
        var oldQuantity = stock.Quantity;
        stock.Quantity += request.AdjustmentQuantity;

        if (stock.Quantity < 0)
            return BadRequest("Stock quantity cannot be negative");

        await _context.SaveChangesAsync();

        // Audit log for stock adjustment
        var productName = $"{stock.Variant.Product.Name} - {stock.Variant.VariantName} @ {stock.Branch.Name}";
        await _auditService.LogStockAdjustmentAsync(
            stock.Id,
            productName,
            oldQuantity,
            stock.Quantity,
            request.AdjustmentQuantity > 0 ? "Stock added" : "Stock removed");

        return Ok(new StockResponse(
            stock.Id,
            stock.TenantId,
            stock.BranchId,
            stock.Branch.Name,
            stock.VariantId,
            stock.Variant.VariantName,
            stock.Variant.Product.Name,
            stock.Quantity,
            stock.CreatedAt));
    }

    /// <summary>
    /// Delete a stock record
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteStock(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var stock = await _context.Stocks.FindAsync(id);
        if (stock == null)
            return NotFound();

        _context.Stocks.Remove(stock);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
