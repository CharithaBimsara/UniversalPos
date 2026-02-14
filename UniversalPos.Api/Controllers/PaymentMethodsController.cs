namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class PaymentMethodsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public PaymentMethodsController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<PaymentMethodDto>>> GetPaymentMethods([FromQuery] bool? isActive)
    {
        var query = _context.PaymentMethods.AsQueryable();
        
        if (isActive.HasValue)
            query = query.Where(pm => pm.IsActive == isActive.Value);
            
        var methods = await query.OrderBy(pm => pm.SortOrder).ThenBy(pm => pm.Name).ToListAsync();
        return Ok(methods.Select(pm => pm.ToDto()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PaymentMethodDto>> GetPaymentMethod(Guid id)
    {
        var method = await _context.PaymentMethods.FindAsync(id);
        if (method == null) return NotFound();
        return Ok(method.ToDto());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<PaymentMethodDto>> CreatePaymentMethod(CreatePaymentMethodRequest request)
    {
        var method = new PaymentMethod
        {
            Name = request.Name,
            Type = Enum.Parse<PaymentMethodType>(request.Type, true),
            Description = request.Description,
            RequiresReference = request.RequiresReference ?? false,
            MinAmount = request.MinAmount,
            MaxAmount = request.MaxAmount,
            ProcessingFeePercent = request.ProcessingFeePercent ?? 0,
            ProcessingFeeFixed = request.ProcessingFeeFixed ?? 0,
            SortOrder = request.SortOrder ?? 0,
            IsActive = true
        };

        _context.PaymentMethods.Add(method);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetPaymentMethod), new { id = method.Id }, method.ToDto());
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> UpdatePaymentMethod(Guid id, UpdatePaymentMethodRequest request)
    {
        var method = await _context.PaymentMethods.FindAsync(id);
        if (method == null) return NotFound();

        if (request.Name != null) method.Name = request.Name;
        if (request.Description != null) method.Description = request.Description;
        if (request.RequiresReference.HasValue) method.RequiresReference = request.RequiresReference.Value;
        if (request.MinAmount.HasValue) method.MinAmount = request.MinAmount;
        if (request.MaxAmount.HasValue) method.MaxAmount = request.MaxAmount;
        if (request.ProcessingFeePercent.HasValue) method.ProcessingFeePercent = request.ProcessingFeePercent.Value;
        if (request.ProcessingFeeFixed.HasValue) method.ProcessingFeeFixed = request.ProcessingFeeFixed.Value;
        if (request.SortOrder.HasValue) method.SortOrder = request.SortOrder.Value;
        if (request.IsActive.HasValue) method.IsActive = request.IsActive.Value;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> DeletePaymentMethod(Guid id)
    {
        var method = await _context.PaymentMethods.FindAsync(id);
        if (method == null) return NotFound();

        method.IsActive = false;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>
    /// Initialize default payment methods for a tenant
    /// </summary>
    [HttpPost("initialize")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<IEnumerable<PaymentMethodDto>>> InitializeDefaults()
    {
        // Check if any exist
        if (await _context.PaymentMethods.AnyAsync())
            return BadRequest(new { message = "Payment methods already exist" });

        var defaults = new List<PaymentMethod>
        {
            new() { Name = "Cash", Type = PaymentMethodType.Cash, SortOrder = 1, IsActive = true },
            new() { Name = "Card", Type = PaymentMethodType.Card, RequiresReference = true, SortOrder = 2, IsActive = true },
            new() { Name = "Mobile Money", Type = PaymentMethodType.MobileMoney, RequiresReference = true, SortOrder = 3, IsActive = true },
            new() { Name = "Bank Transfer", Type = PaymentMethodType.BankTransfer, RequiresReference = true, SortOrder = 4, IsActive = true },
            new() { Name = "Store Credit", Type = PaymentMethodType.StoreCredit, SortOrder = 5, IsActive = true }
        };

        _context.PaymentMethods.AddRange(defaults);
        await _context.SaveChangesAsync();

        return Ok(defaults.Select(pm => pm.ToDto()));
    }
}

// DTOs
public record PaymentMethodDto(
    Guid Id,
    string Name,
    string Type,
    string? Description,
    bool RequiresReference,
    decimal? MinAmount,
    decimal? MaxAmount,
    decimal ProcessingFeePercent,
    decimal ProcessingFeeFixed,
    int SortOrder,
    bool IsActive,
    DateTime CreatedAt
);

public record CreatePaymentMethodRequest(
    string Name,
    string Type, // Cash, Card, MobileMoney, BankTransfer, etc.
    string? Description,
    bool? RequiresReference,
    decimal? MinAmount,
    decimal? MaxAmount,
    decimal? ProcessingFeePercent,
    decimal? ProcessingFeeFixed,
    int? SortOrder
);

public record UpdatePaymentMethodRequest(
    string? Name,
    string? Description,
    bool? RequiresReference,
    decimal? MinAmount,
    decimal? MaxAmount,
    decimal? ProcessingFeePercent,
    decimal? ProcessingFeeFixed,
    int? SortOrder,
    bool? IsActive
);

public static class PaymentMethodExtensions
{
    public static PaymentMethodDto ToDto(this PaymentMethod pm) => new(
        pm.Id, pm.Name, pm.Type.ToString(), pm.Description,
        pm.RequiresReference, pm.MinAmount, pm.MaxAmount,
        pm.ProcessingFeePercent, pm.ProcessingFeeFixed,
        pm.SortOrder, pm.IsActive, pm.CreatedAt
    );
}
