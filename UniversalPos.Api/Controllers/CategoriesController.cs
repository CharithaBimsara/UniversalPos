namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;

    public CategoriesController(ApplicationDbContext context, ICurrentTenantService tenantService)
    {
        _context = context;
        _tenantService = tenantService;
    }

    /// <summary>
    /// Get all categories for the current tenant
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryResponse>>> GetCategories()
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var categories = await _context.Categories
            .Select(c => new CategoryResponse(
                c.Id,
                c.TenantId,
                c.Name,
                c.CreatedAt))
            .ToListAsync();

        return Ok(categories);
    }

    /// <summary>
    /// Get a specific category by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<CategoryResponse>> GetCategory(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var category = await _context.Categories.FindAsync(id);

        if (category == null)
            return NotFound();

        return Ok(new CategoryResponse(
            category.Id,
            category.TenantId,
            category.Name,
            category.CreatedAt));
    }

    /// <summary>
    /// Create a new category
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<CategoryResponse>> CreateCategory(CreateCategoryRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var category = new Category
        {
            Id = Guid.NewGuid(),
            TenantId = _tenantService.TenantId.Value,
            Name = request.Name,
            CreatedAt = DateTime.UtcNow
        };

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        return CreatedAtAction(
            nameof(GetCategory),
            new { id = category.Id },
            new CategoryResponse(
                category.Id,
                category.TenantId,
                category.Name,
                category.CreatedAt));
    }

    /// <summary>
    /// Update an existing category
    /// </summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateCategory(Guid id, UpdateCategoryRequest request)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var category = await _context.Categories.FindAsync(id);
        if (category == null)
            return NotFound();

        category.Name = request.Name;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Delete a category
    /// </summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id)
    {
        if (_tenantService.TenantId == null)
            return BadRequest("X-Tenant-Id header is required");

        var category = await _context.Categories
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id);

        if (category == null)
            return NotFound();

        if (category.Products.Any())
            return BadRequest("Cannot delete category with existing products");

        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
