namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Api.DTOs;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;
using System.Security.Cryptography;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TenantsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public TenantsController(ApplicationDbContext context)
    {
        _context = context;
    }
    
    private Guid? GetCurrentTenantId()
    {
        var tenantClaim = User.FindFirst("tenant_id")?.Value;
        return Guid.TryParse(tenantClaim, out var tenantId) ? tenantId : null;
    }
    
    private bool IsSuperAdmin()
    {
        return User.IsInRole("SuperAdmin");
    }
    
    /// <summary>
    /// Generate a secure random password
    /// </summary>
    private static string GenerateSecurePassword(int length = 12)
    {
        const string upperCase = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        const string lowerCase = "abcdefghijklmnopqrstuvwxyz";
        const string digits = "0123456789";
        const string special = "!@#$%^&*";
        
        var password = new char[length];
        var allChars = upperCase + lowerCase + digits + special;
        
        // Ensure at least one of each type
        password[0] = upperCase[RandomNumberGenerator.GetInt32(upperCase.Length)];
        password[1] = lowerCase[RandomNumberGenerator.GetInt32(lowerCase.Length)];
        password[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        password[3] = special[RandomNumberGenerator.GetInt32(special.Length)];
        
        // Fill the rest randomly
        for (int i = 4; i < length; i++)
        {
            password[i] = allChars[RandomNumberGenerator.GetInt32(allChars.Length)];
        }
        
        // Shuffle the password
        return new string(password.OrderBy(_ => RandomNumberGenerator.GetInt32(1000)).ToArray());
    }

    /// <summary>
    /// Create a new tenant with an admin user (SuperAdmin only)
    /// Returns the admin credentials so they can be shared with the tenant
    /// </summary>
    [HttpPost("with-admin")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<TenantWithAdminResponse>> CreateTenantWithAdmin(CreateTenantWithAdminRequest request)
    {
        // Verify the plan exists
        var plan = await _context.SubscriptionPlans.FindAsync(request.PlanId);
        if (plan == null)
            return BadRequest("Invalid subscription plan ID");

        // Check if email already exists
        var emailExists = await _context.Users.AnyAsync(u => u.Email == request.Email);
        if (emailExists)
            return BadRequest("Email already exists");

        // Generate password if not provided or use the provided one
        var adminPassword = string.IsNullOrEmpty(request.AdminPassword) 
            ? GenerateSecurePassword() 
            : request.AdminPassword;

        // Create the tenant
        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            BusinessName = request.BusinessName,
            Email = request.Email,
            Phone = request.Phone,
            Address = request.Address,
            PlanId = request.PlanId,
            PlanStartDate = DateTime.UtcNow,
            IsTrialActive = plan.TrialDays > 0,
            TrialEndDate = plan.TrialDays > 0 ? DateTime.UtcNow.AddDays(plan.TrialDays) : null,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Tenants.Add(tenant);

        // Create the admin user for this tenant
        var adminUser = new User
        {
            Id = Guid.NewGuid(),
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
            Name = request.AdminName,
            Phone = request.AdminPhone,
            Role = UserRole.Admin,
            TenantId = tenant.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        _context.Users.Add(adminUser);
        await _context.SaveChangesAsync();

        // Return response with credentials - SuperAdmin can share these with the tenant
        return CreatedAtAction(
            nameof(GetTenant),
            new { id = tenant.Id },
            new TenantWithAdminResponse(
                tenant.Id,
                tenant.Name,
                plan.Name,
                tenant.CreatedAt,
                adminUser.Id,
                adminUser.Email,
                adminPassword,  // Return plain password (only time it's visible!)
                adminUser.Name));
    }

    /// <summary>
    /// Get all tenants (SuperAdmin only) or current tenant (Admin)
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<IEnumerable<TenantResponse>>> GetTenants()
    {
        IQueryable<Tenant> query = _context.Tenants.Include(t => t.Plan);
        
        // Admin can only see their own tenant
        if (!IsSuperAdmin())
        {
            var tenantId = GetCurrentTenantId();
            if (!tenantId.HasValue)
                return Ok(Array.Empty<TenantResponse>());
            
            query = query.Where(t => t.Id == tenantId.Value);
        }
        
        var tenants = await query
            .Select(t => new TenantResponse(
                t.Id,
                t.Name,
                t.PlanId,
                t.Plan.Name,
                t.ConnectionString,
                t.CreatedAt))
            .ToListAsync();

        return Ok(tenants);
    }

    /// <summary>
    /// Get a specific tenant by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<TenantResponse>> GetTenant(Guid id)
    {
        // Admin can only view their own tenant
        if (!IsSuperAdmin())
        {
            var currentTenantId = GetCurrentTenantId();
            if (!currentTenantId.HasValue || currentTenantId.Value != id)
                return Forbid();
        }
        
        var tenant = await _context.Tenants
            .Include(t => t.Plan)
            .FirstOrDefaultAsync(t => t.Id == id);

        if (tenant == null)
            return NotFound();

        return Ok(new TenantResponse(
            tenant.Id,
            tenant.Name,
            tenant.PlanId,
            tenant.Plan.Name,
            tenant.ConnectionString,
            tenant.CreatedAt));
    }

    /// <summary>
    /// Register a new tenant (shop) - SuperAdmin only
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<ActionResult<TenantResponse>> CreateTenant(CreateTenantRequest request)
    {
        // Verify the plan exists
        var planExists = await _context.SubscriptionPlans.AnyAsync(p => p.Id == request.PlanId);
        if (!planExists)
            return BadRequest("Invalid subscription plan ID");

        var tenant = new Tenant
        {
            Id = Guid.NewGuid(),
            Name = request.Name,
            PlanId = request.PlanId,
            ConnectionString = request.ConnectionString,
            CreatedAt = DateTime.UtcNow
        };

        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        var plan = await _context.SubscriptionPlans.FindAsync(request.PlanId);

        return CreatedAtAction(
            nameof(GetTenant),
            new { id = tenant.Id },
            new TenantResponse(
                tenant.Id,
                tenant.Name,
                tenant.PlanId,
                plan?.Name,
                tenant.ConnectionString,
                tenant.CreatedAt));
    }

    /// <summary>
    /// Update an existing tenant (own tenant or SuperAdmin)
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> UpdateTenant(Guid id, UpdateTenantRequest request)
    {
        // Admin can only update their own tenant
        if (!IsSuperAdmin())
        {
            var currentTenantId = GetCurrentTenantId();
            if (!currentTenantId.HasValue || currentTenantId.Value != id)
                return Forbid();
        }
        
        var tenant = await _context.Tenants.FindAsync(id);
        if (tenant == null)
            return NotFound();

        tenant.Name = request.Name;
        tenant.BusinessName = request.BusinessName;
        tenant.Email = request.Email;
        tenant.Phone = request.Phone;
        tenant.Address = request.Address;
        tenant.LogoUrl = request.LogoUrl;
        tenant.ReceiptHeader = request.ReceiptHeader;
        tenant.ReceiptFooter = request.ReceiptFooter;
        tenant.TaxNumber = request.TaxNumber;
        tenant.Currency = request.Currency;
        tenant.CurrencySymbol = request.CurrencySymbol;
        tenant.Timezone = request.Timezone;
        tenant.IsActive = request.IsActive;

        await _context.SaveChangesAsync();

        return NoContent();
    }
    
    /// <summary>
    /// Update tenant subscription plan (SuperAdmin only)
    /// </summary>
    [HttpPut("{id:guid}/plan")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> UpdateTenantPlan(Guid id, [FromBody] Guid planId)
    {
        var tenant = await _context.Tenants.FindAsync(id);
        if (tenant == null)
            return NotFound();

        var plan = await _context.SubscriptionPlans.FindAsync(planId);
        if (plan == null)
            return BadRequest("Invalid subscription plan ID");

        tenant.PlanId = planId;
        tenant.PlanStartDate = DateTime.UtcNow;
        // Reset trial if upgrading
        tenant.IsTrialActive = false;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Delete a tenant (SuperAdmin only)
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin")]
    public async Task<IActionResult> DeleteTenant(Guid id)
    {
        var tenant = await _context.Tenants.FindAsync(id);
        if (tenant == null)
            return NotFound();

        _context.Tenants.Remove(tenant);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
