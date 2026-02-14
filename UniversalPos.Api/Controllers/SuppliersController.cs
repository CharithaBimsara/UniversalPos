namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SuppliersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public SuppliersController(ApplicationDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<ActionResult<IEnumerable<SupplierDto>>> GetSuppliers([FromQuery] bool? isActive)
    {
        var query = _context.Suppliers.AsQueryable();
        
        if (isActive.HasValue)
            query = query.Where(s => s.IsActive == isActive.Value);
            
        var suppliers = await query.OrderBy(s => s.Name).ToListAsync();
        return Ok(suppliers.Select(s => s.ToDto()));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<SupplierDto>> GetSupplier(Guid id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null) return NotFound();
        return Ok(supplier.ToDto());
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<ActionResult<SupplierDto>> CreateSupplier(CreateSupplierRequest request)
    {
        var supplier = new Supplier
        {
            Name = request.Name,
            ContactPerson = request.ContactPerson,
            Email = request.Email,
            Phone = request.Phone,
            Address = request.Address,
            City = request.City,
            Country = request.Country,
            TaxNumber = request.TaxNumber,
            BankAccount = request.BankAccount,
            Notes = request.Notes,
            IsActive = true
        };

        _context.Suppliers.Add(supplier);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetSupplier), new { id = supplier.Id }, supplier.ToDto());
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin,Manager")]
    public async Task<IActionResult> UpdateSupplier(Guid id, UpdateSupplierRequest request)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null) return NotFound();

        supplier.Name = request.Name ?? supplier.Name;
        supplier.ContactPerson = request.ContactPerson ?? supplier.ContactPerson;
        supplier.Email = request.Email ?? supplier.Email;
        supplier.Phone = request.Phone ?? supplier.Phone;
        supplier.Address = request.Address ?? supplier.Address;
        supplier.City = request.City ?? supplier.City;
        supplier.Country = request.Country ?? supplier.Country;
        supplier.TaxNumber = request.TaxNumber ?? supplier.TaxNumber;
        supplier.BankAccount = request.BankAccount ?? supplier.BankAccount;
        supplier.Notes = request.Notes ?? supplier.Notes;
        supplier.IsActive = request.IsActive ?? supplier.IsActive;

        await _context.SaveChangesAsync();
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> DeleteSupplier(Guid id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null) return NotFound();

        // Soft delete - just deactivate
        supplier.IsActive = false;
        await _context.SaveChangesAsync();
        return NoContent();
    }
}

// DTOs
public record SupplierDto(
    Guid Id,
    string Name,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Address,
    string? City,
    string? Country,
    string? TaxNumber,
    string? BankAccount,
    string? Notes,
    decimal Balance,
    bool IsActive,
    DateTime CreatedAt
);

public record CreateSupplierRequest(
    string Name,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Address,
    string? City,
    string? Country,
    string? TaxNumber,
    string? BankAccount,
    string? Notes
);

public record UpdateSupplierRequest(
    string? Name,
    string? ContactPerson,
    string? Email,
    string? Phone,
    string? Address,
    string? City,
    string? Country,
    string? TaxNumber,
    string? BankAccount,
    string? Notes,
    bool? IsActive
);

public static class SupplierExtensions
{
    public static SupplierDto ToDto(this Supplier s) => new(
        s.Id, s.Name, s.ContactPerson, s.Email, s.Phone,
        s.Address, s.City, s.Country, s.TaxNumber, s.BankAccount,
        s.Notes, s.Balance, s.IsActive, s.CreatedAt
    );
}
