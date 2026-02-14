namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
public class BranchesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public BranchesController(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    /// <summary>
    /// Get all branches for the current tenant
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<BranchResponse>>> GetBranches()
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var branches = await _context.Branches
            .Select(b => new BranchResponse(
                b.Id,
                b.TenantId,
                b.Name,
                b.Location,
                b.CreatedAt))
            .ToListAsync();

        return Ok(branches);
    }

    /// <summary>
    /// Get a specific branch by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BranchResponse>> GetBranch(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var branch = await _context.Branches.FindAsync(id);

        if (branch == null)
            return NotFound();

        return Ok(new BranchResponse(
            branch.Id,
            branch.TenantId,
            branch.Name,
            branch.Location,
            branch.CreatedAt));
    }

    /// <summary>
    /// Create a new branch
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<BranchResponse>> CreateBranch(CreateBranchRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var branch = new Branch
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantService.TenantId.Value,
            Name = request.Name,
            Location = request.Location,
            CreatedAt = DateTime.UtcNow
        };

        _context.Branches.Add(branch);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetBranch),
            new { id = branch.Id },
            new BranchResponse(
                branch.Id,
                branch.TenantId,
                branch.Name,
                branch.Location,
                branch.CreatedAt));
    }

    /// <summary>
    /// Update an existing branch
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateBranch(Guid id, UpdateBranchRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var branch = await _context.Branches.FindAsync(id);
        if (branch == null)
            return NotFound();

        branch.Name = request.Name;
        branch.Location = request.Location;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Delete a branch
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteBranch(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var branch = await _context.Branches
            .Include(b => b.Stocks)
            .Include(b => b.Orders)
            .FirstOrDefaultAsync(b => b.Id == id);

        if (branch == null)
            return NotFound();

        if (branch.Stocks.Any() || branch.Orders.Any())
            return BadRequest("Cannot delete branch with existing stock or orders");

        _context.Branches.Remove(branch);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
