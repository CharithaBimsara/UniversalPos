namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class DiscountsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public DiscountsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<DiscountDto>>> GetDiscounts([FromQuery] bool? isActive)
    {
        var query = _context.Discounts.AsQueryable();
        
        if (isActive.HasValue)
            query = query.Where(d => d.IsActive == isActive.Value);
            
        var discounts = await query.OrderBy(d => d.Name).ToListAsync();
        return Ok(discounts.Select(d => d.ToDto()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<DiscountDto>> GetDiscount(Guid id)
    {
        var discount = await _context.Discounts.FindAsync(id);
        if (discount == null) return NotFound();
        return Ok(discount.ToDto());
    }

    /// <summary>
    /// Validate a discount code for use
    /// </summary>
    [HttpGet("validate/{code}")]
    public async Task<ActionResult<DiscountDto>> ValidateDiscount(string code, [FromQuery] decimal orderAmount)
    {
        var discount = await _context.Discounts
            .FirstOrDefaultAsync(d => d.Code.ToLower() == code.ToLower() && d.IsActive);

        if (discount == null)
            return NotFound(new { message = "Invalid discount code" });

        // Check validity
        var now = DateTime.UtcNow;
        if (discount.StartDate.HasValue && discount.StartDate > now)
            return BadRequest(new { message = "Discount is not yet active" });
        if (discount.EndDate.HasValue && discount.EndDate < now)
            return BadRequest(new { message = "Discount has expired" });
        if (discount.MaxUsageCount.HasValue && discount.UsageCount >= discount.MaxUsageCount)
            return BadRequest(new { message = "Discount usage limit reached" });
        if (discount.MinOrderAmount.HasValue && orderAmount < discount.MinOrderAmount)
            return BadRequest(new { message = $"Minimum order amount is {discount.MinOrderAmount}" });

        return Ok(discount.ToDto());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<DiscountDto>> CreateDiscount(CreateDiscountRequest request)
    {
        // Check if code already exists
        if (await _context.Discounts.AnyAsync(d => d.Code.ToLower() == request.Code.ToLower()))
            return BadRequest(new { message = "Discount code already exists" });

        var discount = new Discount
        {
            Name = request.Name,
            Code = request.Code.ToUpper(),
            Description = request.Description,
            Type = Enum.Parse<DiscountType>(request.Type, true),
            Value = request.Value,
            MinOrderAmount = request.MinOrderAmount,
            MaxDiscountAmount = request.MaxDiscountAmount,
            MaxUsageCount = request.MaxUsageCount,
            MaxUsagePerCustomer = request.MaxUsagePerCustomer,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            AppliesToAllProducts = request.AppliesToAllProducts ?? true,
            IsActive = true
        };

        _context.Discounts.Add(discount);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetDiscount), new { id = discount.Id }, discount.ToDto());
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<IActionResult> UpdateDiscount(Guid id, UpdateDiscountRequest request)
    {
        var discount = await _context.Discounts.FindAsync(id);
        if (discount == null) return NotFound();

        if (request.Name != null) discount.Name = request.Name;
        if (request.Description != null) discount.Description = request.Description;
        if (request.Value.HasValue) discount.Value = request.Value.Value;
        if (request.MinOrderAmount.HasValue) discount.MinOrderAmount = request.MinOrderAmount;
        if (request.MaxDiscountAmount.HasValue) discount.MaxDiscountAmount = request.MaxDiscountAmount;
        if (request.MaxUsageCount.HasValue) discount.MaxUsageCount = request.MaxUsageCount;
        if (request.StartDate.HasValue) discount.StartDate = request.StartDate;
        if (request.EndDate.HasValue) discount.EndDate = request.EndDate;
        if (request.IsActive.HasValue) discount.IsActive = request.IsActive.Value;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> DeleteDiscount(Guid id)
    {
        var discount = await _context.Discounts.FindAsync(id);
        if (discount == null) return NotFound();

        // Soft delete
        discount.IsActive = false;
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

// DTOs
public record DiscountDto(
    Guid Id,
    string Name,
    string Code,
    string? Description,
    string Type,
    decimal Value,
    decimal? MinOrderAmount,
    decimal? MaxDiscountAmount,
    int? MaxUsageCount,
    int? MaxUsagePerCustomer,
    int UsageCount,
    DateTime? StartDate,
    DateTime? EndDate,
    bool IsActive,
    bool AppliesToAllProducts,
    DateTime CreatedAt
);

public record CreateDiscountRequest(
    string Name,
    string Code,
    string? Description,
    string Type, // Percentage, FixedAmount, BuyXGetY, FreeShipping
    decimal Value,
    decimal? MinOrderAmount,
    decimal? MaxDiscountAmount,
    int? MaxUsageCount,
    int? MaxUsagePerCustomer,
    DateTime? StartDate,
    DateTime? EndDate,
    bool? AppliesToAllProducts
);

public record UpdateDiscountRequest(
    string? Name,
    string? Description,
    decimal? Value,
    decimal? MinOrderAmount,
    decimal? MaxDiscountAmount,
    int? MaxUsageCount,
    DateTime? StartDate,
    DateTime? EndDate,
    bool? IsActive
);

public static class DiscountExtensions
{
    public static DiscountDto ToDto(this Discount d) => new(
        d.Id, d.Name, d.Code, d.Description, d.Type.ToString(),
        d.Value, d.MinOrderAmount, d.MaxDiscountAmount,
        d.MaxUsageCount, d.MaxUsagePerCustomer, d.UsageCount,
        d.StartDate, d.EndDate, d.IsActive, d.AppliesToAllProducts,
        d.CreatedAt
    );
}
