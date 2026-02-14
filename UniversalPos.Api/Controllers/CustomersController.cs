namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public CustomersController(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    /// <summary>
    /// Get all customers for the current tenant
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CustomerResponse>>> GetCustomers()
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var customers = await _context.Customers
            .Select(c => new CustomerResponse(
                c.Id,
                c.TenantId,
                c.Name,
                c.Mobile,
                c.CreatedAt))
            .ToListAsync();

        return Ok(customers);
    }

    /// <summary>
    /// Get a specific customer by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CustomerResponse>> GetCustomer(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var customer = await _context.Customers.FindAsync(id);

        if (customer == null)
            return NotFound();

        return Ok(new CustomerResponse(
            customer.Id,
            customer.TenantId,
            customer.Name,
            customer.Mobile,
            customer.CreatedAt));
    }

    /// <summary>
    /// Search customer by mobile number
    /// </summary>
    [HttpGet("mobile/{mobile}")]
    public async Task<ActionResult<CustomerResponse>> GetCustomerByMobile(string mobile)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var customer = await _context.Customers
            .FirstOrDefaultAsync(c => c.Mobile == mobile);

        if (customer == null)
            return NotFound();

        return Ok(new CustomerResponse(
            customer.Id,
            customer.TenantId,
            customer.Name,
            customer.Mobile,
            customer.CreatedAt));
    }

    /// <summary>
    /// Create a new customer
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CustomerResponse>> CreateCustomer(CreateCustomerRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantService.TenantId.Value,
            Name = request.Name,
            Mobile = request.Mobile,
            CreatedAt = DateTime.UtcNow
        };

        _context.Customers.Add(customer);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetCustomer),
            new { id = customer.Id },
            new CustomerResponse(
                customer.Id,
                customer.TenantId,
                customer.Name,
                customer.Mobile,
                customer.CreatedAt));
    }

    /// <summary>
    /// Update an existing customer
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCustomer(Guid id, UpdateCustomerRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var customer = await _context.Customers.FindAsync(id);
        if (customer == null)
            return NotFound();

        customer.Name = request.Name;
        customer.Mobile = request.Mobile;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Delete a customer
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCustomer(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var customer = await _context.Customers
            .Include(c => c.Orders)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (customer == null)
            return NotFound();

        if (customer.Orders.Any())
            return BadRequest("Cannot delete customer with existing orders");

        _context.Customers.Remove(customer);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
