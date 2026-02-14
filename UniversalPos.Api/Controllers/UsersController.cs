namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using UniversalPos.Api.DTOs;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public UsersController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// Get all users for current tenant (Admin only)
    /// </summary>
    [HttpGet]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetUsers()
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser == null) return Unauthorized();

        IQueryable<User> query = _context.Users
            .Include(u => u.Tenant)
            .Include(u => u.Branch);

        // SuperAdmin can see all users, Admin can only see users in their tenant
        if (currentUser.Role != UserRole.SuperAdmin && currentUser.TenantId.HasValue)
        {
            query = query.Where(u => u.TenantId == currentUser.TenantId);
        }

        var users = await query
            .OrderBy(u => u.Name)
            .ToListAsync();

        return Ok(users.Select(u => u.ToDto()));
    }

    /// <summary>
    /// Get user by ID
    /// </summary>
    [HttpGet("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<UserDto>> GetUser(Guid id)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser == null) return Unauthorized();

        var user = await _context.Users
            .Include(u => u.Tenant)
            .Include(u => u.Branch)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
            return NotFound();

        // Check permission
        if (currentUser.Role != UserRole.SuperAdmin && 
            currentUser.TenantId != user.TenantId)
            return Forbid();

        return Ok(user.ToDto());
    }

    /// <summary>
    /// Create a new user (Admin creates users for their tenant)
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<UserDto>> CreateUser(CreateUserRequest request)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser == null) return Unauthorized();

        // Check if email already exists
        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == request.Email.ToLower()))
            return BadRequest(new { message = "Email already registered" });

        // Parse role
        if (!Enum.TryParse<UserRole>(request.Role, true, out var role))
            return BadRequest(new { message = "Invalid role" });

        // Only SuperAdmin can create SuperAdmin users
        if (role == UserRole.SuperAdmin && currentUser.Role != UserRole.SuperAdmin)
            return Forbid();

        // Admin can only create users for their own tenant
        Guid? tenantId = currentUser.TenantId;
        if (currentUser.Role == UserRole.SuperAdmin && role != UserRole.SuperAdmin)
        {
            // SuperAdmin creating tenant user - need tenant context from header
            var tenantHeader = Request.Headers["X-Tenant-Id"].FirstOrDefault();
            if (string.IsNullOrEmpty(tenantHeader) || !Guid.TryParse(tenantHeader, out var parsedTenantId))
                return BadRequest(new { message = "X-Tenant-Id header required for creating tenant users" });
            tenantId = parsedTenantId;
        }

        // Validate branch belongs to tenant
        if (request.BranchId.HasValue && tenantId.HasValue)
        {
            var branchExists = await _context.Branches
                .AnyAsync(b => b.Id == request.BranchId && b.TenantId == tenantId);
            if (!branchExists)
                return BadRequest(new { message = "Invalid branch" });
        }

        // Check tenant user limit
        if (tenantId.HasValue)
        {
            var tenant = await _context.Tenants
                .Include(t => t.Plan)
                .FirstOrDefaultAsync(t => t.Id == tenantId);
            
            if (tenant != null)
            {
                var currentUserCount = await _context.Users.CountAsync(u => u.TenantId == tenantId);
                if (currentUserCount >= tenant.Plan.MaxUsers)
                    return BadRequest(new { message = $"User limit reached. Your plan allows {tenant.Plan.MaxUsers} users." });
            }
        }

        var user = new User
        {
            Email = request.Email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),
            Name = request.Name,
            Phone = request.Phone,
            Role = role,
            TenantId = role == UserRole.SuperAdmin ? null : tenantId,
            BranchId = request.BranchId,
            IsActive = true
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        // Reload with relationships
        user = await _context.Users
            .Include(u => u.Tenant)
            .Include(u => u.Branch)
            .FirstAsync(u => u.Id == user.Id);

        return CreatedAtAction(nameof(GetUser), new { id = user.Id }, user.ToDto());
    }

    /// <summary>
    /// Update user
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<ActionResult<UserDto>> UpdateUser(Guid id, UpdateUserRequest request)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser == null) return Unauthorized();

        var user = await _context.Users
            .Include(u => u.Tenant)
            .Include(u => u.Branch)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
            return NotFound();

        // Check permission
        if (currentUser.Role != UserRole.SuperAdmin && currentUser.TenantId != user.TenantId)
            return Forbid();

        // Parse role
        if (!Enum.TryParse<UserRole>(request.Role, true, out var role))
            return BadRequest(new { message = "Invalid role" });

        // Only SuperAdmin can modify SuperAdmin users
        if (user.Role == UserRole.SuperAdmin && currentUser.Role != UserRole.SuperAdmin)
            return Forbid();

        // Only SuperAdmin can create SuperAdmin role
        if (role == UserRole.SuperAdmin && currentUser.Role != UserRole.SuperAdmin)
            return Forbid();

        // Validate branch if provided
        if (request.BranchId.HasValue && user.TenantId.HasValue)
        {
            var branchExists = await _context.Branches
                .AnyAsync(b => b.Id == request.BranchId && b.TenantId == user.TenantId);
            if (!branchExists)
                return BadRequest(new { message = "Invalid branch" });
        }

        user.Name = request.Name;
        user.Phone = request.Phone;
        user.Role = role;
        user.BranchId = request.BranchId;
        user.IsActive = request.IsActive;

        await _context.SaveChangesAsync();

        return Ok(user.ToDto());
    }

    /// <summary>
    /// Delete user
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> DeleteUser(Guid id)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser == null) return Unauthorized();

        // Cannot delete yourself
        if (currentUser.Id == id)
            return BadRequest(new { message = "Cannot delete your own account" });

        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return NotFound();

        // Check permission
        if (currentUser.Role != UserRole.SuperAdmin && currentUser.TenantId != user.TenantId)
            return Forbid();

        // Only SuperAdmin can delete SuperAdmin users
        if (user.Role == UserRole.SuperAdmin && currentUser.Role != UserRole.SuperAdmin)
            return Forbid();

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>
    /// Reset user password (Admin only)
    /// </summary>
    [HttpPost("{id:guid}/reset-password")]
    [Authorize(Roles = "SuperAdmin,Admin")]
    public async Task<IActionResult> ResetPassword(Guid id, [FromBody] string newPassword)
    {
        var currentUser = await GetCurrentUserAsync();
        if (currentUser == null) return Unauthorized();

        var user = await _context.Users.FindAsync(id);
        if (user == null)
            return NotFound();

        // Check permission
        if (currentUser.Role != UserRole.SuperAdmin && currentUser.TenantId != user.TenantId)
            return Forbid();

        if (string.IsNullOrEmpty(newPassword) || newPassword.Length < 6)
            return BadRequest(new { message = "Password must be at least 6 characters" });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
        user.FailedLoginAttempts = 0;
        user.LockoutEndAt = null;
        await _context.SaveChangesAsync();

        return Ok(new { message = "Password reset successfully" });
    }

    private async Task<User?> GetCurrentUserAsync()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdClaim, out var userId))
            return null;

        return await _context.Users
            .Include(u => u.Tenant)
            .FirstOrDefaultAsync(u => u.Id == userId);
    }
}
