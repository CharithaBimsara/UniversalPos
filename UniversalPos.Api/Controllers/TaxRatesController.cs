namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TaxRatesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TaxRatesController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<TaxRateDto>>> GetTaxRates([FromQuery] bool? isActive)
    {
        var query = _context.TaxRates.AsQueryable();
        
        if (isActive.HasValue)
            query = query.Where(t => t.IsActive == isActive.Value);
            
        var taxRates = await query.OrderBy(t => t.Name).ToListAsync();
        return Ok(taxRates.Select(t => t.ToDto()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaxRateDto>> GetTaxRate(Guid id)
    {
        var taxRate = await _context.TaxRates.FindAsync(id);
        if (taxRate == null) return NotFound();
        return Ok(taxRate.ToDto());
    }

    [HttpGet("default")]
    public async Task<ActionResult<TaxRateDto>> GetDefaultTaxRate()
    {
        var taxRate = await _context.TaxRates
            .FirstOrDefaultAsync(t => t.IsDefault && t.IsActive);
        
        if (taxRate == null)
            return NotFound(new { message = "No default tax rate configured" });
            
        return Ok(taxRate.ToDto());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<TaxRateDto>> CreateTaxRate(CreateTaxRateRequest request)
    {
        // Check if code already exists
        if (await _context.TaxRates.AnyAsync(t => t.Code.ToLower() == request.Code.ToLower()))
            return BadRequest(new { message = "Tax code already exists" });

        // If this is default, unset other defaults
        if (request.IsDefault)
        {
            var existingDefaults = await _context.TaxRates.Where(t => t.IsDefault).ToListAsync();
            foreach (var def in existingDefaults)
                def.IsDefault = false;
        }

        var taxRate = new TaxRate
        {
            Name = request.Name,
            Code = request.Code.ToUpper(),
            Rate = request.Rate,
            IsDefault = request.IsDefault,
            IsInclusive = request.IsInclusive ?? true,
            IsActive = true
        };

        _context.TaxRates.Add(taxRate);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetTaxRate), new { id = taxRate.Id }, taxRate.ToDto());
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> UpdateTaxRate(Guid id, UpdateTaxRateRequest request)
    {
        var taxRate = await _context.TaxRates.FindAsync(id);
        if (taxRate == null) return NotFound();

        if (request.Name != null) taxRate.Name = request.Name;
        if (request.Rate.HasValue) taxRate.Rate = request.Rate.Value;
        if (request.IsInclusive.HasValue) taxRate.IsInclusive = request.IsInclusive.Value;
        if (request.IsActive.HasValue) taxRate.IsActive = request.IsActive.Value;
        
        if (request.IsDefault.HasValue && request.IsDefault.Value)
        {
            // Unset other defaults
            var existingDefaults = await _context.TaxRates
                .Where(t => t.IsDefault && t.Id != id).ToListAsync();
            foreach (var def in existingDefaults)
                def.IsDefault = false;
            taxRate.IsDefault = true;
        }

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> DeleteTaxRate(Guid id)
    {
        var taxRate = await _context.TaxRates.FindAsync(id);
        if (taxRate == null) return NotFound();

        // Soft delete
        taxRate.IsActive = false;
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

// DTOs
public record TaxRateDto(
    Guid Id,
    string Name,
    string Code,
    decimal Rate,
    bool IsDefault,
    bool IsInclusive,
    bool IsActive,
    DateTime CreatedAt
);

public record CreateTaxRateRequest(
    string Name,
    string Code,
    decimal Rate,
    bool IsDefault = false,
    bool? IsInclusive = true
);

public record UpdateTaxRateRequest(
    string? Name,
    decimal? Rate,
    bool? IsDefault,
    bool? IsInclusive,
    bool? IsActive
);

public static class TaxRateExtensions
{
    public static TaxRateDto ToDto(this TaxRate t) => new(
        t.Id, t.Name, t.Code, t.Rate, t.IsDefault, t.IsInclusive, t.IsActive, t.CreatedAt
    );
}
