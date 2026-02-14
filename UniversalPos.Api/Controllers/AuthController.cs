namespace UniversalPos.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using UniversalPos.Api.DTOs;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;

    public AuthController(ApplicationDbContext context, IConfiguration configuration)
    {
        _context = context;
        _configuration = configuration;
    }

    /// <summary>
    /// Login with email and password
    /// </summary>
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request)
    {
        var user = await _context.Users
            .Include(u => u.Tenant)
            .Include(u => u.Branch)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

        if (user == null)
            return Unauthorized(new { message = "Invalid email or password" });

        if (!user.IsActive)
            return Unauthorized(new { message = "Account is disabled" });

        if (user.IsLockedOut)
            return Unauthorized(new { message = "Account is locked. Please try again later." });

        if (!VerifyPassword(request.Password, user.PasswordHash))
        {
            user.FailedLoginAttempts++;
            if (user.FailedLoginAttempts >= 5)
            {
                user.LockoutEndAt = DateTime.UtcNow.AddMinutes(15);
            }
            await _context.SaveChangesAsync();
            return Unauthorized(new { message = "Invalid email or password" });
        }

        // Reset failed attempts on successful login
        user.FailedLoginAttempts = 0;
        user.LockoutEndAt = null;
        user.LastLoginAt = DateTime.UtcNow;

        // Generate tokens
        var accessToken = GenerateAccessToken(user);
        var refreshToken = GenerateRefreshToken();

        // Save refresh token
        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            Token = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        _context.RefreshTokens.Add(refreshTokenEntity);
        await _context.SaveChangesAsync();

        return Ok(new AuthResponse(
            accessToken,
            refreshToken,
            DateTime.UtcNow.AddHours(1),
            user.ToDto()
        ));
    }

    /// <summary>
    /// Register a new tenant with admin user (public registration)
    /// </summary>
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(CreateTenantWithAdminRequest request)
    {
        // Check if email already exists
        if (await _context.Users.AnyAsync(u => u.Email.ToLower() == request.Email.ToLower()))
            return BadRequest(new { message = "Email already registered" });

        // Verify plan exists
        var plan = await _context.SubscriptionPlans.FindAsync(request.PlanId);
        if (plan == null)
            return BadRequest(new { message = "Invalid subscription plan" });

        // Create tenant
        var tenant = new Tenant
        {
            Name = request.Name,
            BusinessName = request.BusinessName,
            Email = request.Email,
            Phone = request.Phone,
            Address = request.Address,
            PlanId = request.PlanId,
            IsTrialActive = plan.TrialDays > 0,
            TrialEndDate = plan.TrialDays > 0 ? DateTime.UtcNow.AddDays(plan.TrialDays) : null,
            PlanStartDate = DateTime.UtcNow
        };
        _context.Tenants.Add(tenant);
        await _context.SaveChangesAsync();

        // Create admin user
        var user = new User
        {
            Email = request.Email,
            PasswordHash = HashPassword(request.AdminPassword),
            Name = request.AdminName,
            Phone = request.AdminPhone,
            Role = UserRole.Admin,
            TenantId = tenant.Id,
            IsActive = true,
            LastLoginAt = DateTime.UtcNow
        };
        _context.Users.Add(user);

        // Create default branch
        var branch = new Branch
        {
            TenantId = tenant.Id,
            Name = "Main Branch",
            Location = request.Address
        };
        _context.Branches.Add(branch);
        
        await _context.SaveChangesAsync();

        // Assign user to default branch
        user.BranchId = branch.Id;
        await _context.SaveChangesAsync();

        // Reload user with relationships
        user = await _context.Users
            .Include(u => u.Tenant)
            .Include(u => u.Branch)
            .FirstAsync(u => u.Id == user.Id);

        // Generate tokens
        var accessToken = GenerateAccessToken(user);
        var refreshToken = GenerateRefreshToken();

        var refreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            Token = refreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        _context.RefreshTokens.Add(refreshTokenEntity);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(GetCurrentUser), new AuthResponse(
            accessToken,
            refreshToken,
            DateTime.UtcNow.AddHours(1),
            user.ToDto()
        ));
    }

    /// <summary>
    /// Refresh access token using refresh token
    /// </summary>
    [HttpPost("refresh")]
    public async Task<ActionResult<AuthResponse>> RefreshToken(RefreshTokenRequest request)
    {
        var refreshToken = await _context.RefreshTokens
            .Include(r => r.User)
                .ThenInclude(u => u.Tenant)
            .Include(r => r.User)
                .ThenInclude(u => u.Branch)
            .FirstOrDefaultAsync(r => r.Token == request.RefreshToken);

        if (refreshToken == null || !refreshToken.IsActive)
            return Unauthorized(new { message = "Invalid refresh token" });

        var user = refreshToken.User;
        if (!user.IsActive)
            return Unauthorized(new { message = "Account is disabled" });

        // Revoke old refresh token
        refreshToken.RevokedAt = DateTime.UtcNow;
        refreshToken.ReasonRevoked = "Replaced by new token";

        // Generate new tokens
        var newAccessToken = GenerateAccessToken(user);
        var newRefreshToken = GenerateRefreshToken();

        refreshToken.ReplacedByToken = newRefreshToken;

        var newRefreshTokenEntity = new RefreshToken
        {
            UserId = user.Id,
            Token = newRefreshToken,
            ExpiresAt = DateTime.UtcNow.AddDays(7)
        };
        _context.RefreshTokens.Add(newRefreshTokenEntity);
        await _context.SaveChangesAsync();

        return Ok(new AuthResponse(
            newAccessToken,
            newRefreshToken,
            DateTime.UtcNow.AddHours(1),
            user.ToDto()
        ));
    }

    /// <summary>
    /// Logout and revoke refresh token
    /// </summary>
    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] RefreshTokenRequest? request)
    {
        if (request != null && !string.IsNullOrEmpty(request.RefreshToken))
        {
            var token = await _context.RefreshTokens
                .FirstOrDefaultAsync(r => r.Token == request.RefreshToken);
            
            if (token != null)
            {
                token.RevokedAt = DateTime.UtcNow;
                token.ReasonRevoked = "Logged out";
                await _context.SaveChangesAsync();
            }
        }

        return Ok(new { message = "Logged out successfully" });
    }

    /// <summary>
    /// Get current authenticated user
    /// </summary>
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserDto>> GetCurrentUser()
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        var user = await _context.Users
            .Include(u => u.Tenant)
            .Include(u => u.Branch)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
            return NotFound();

        return Ok(user.ToDto());
    }

    /// <summary>
    /// Change password for current user
    /// </summary>
    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        var userId = GetCurrentUserId();
        if (userId == null)
            return Unauthorized();

        var user = await _context.Users.FindAsync(userId);
        if (user == null)
            return NotFound();

        if (!VerifyPassword(request.CurrentPassword, user.PasswordHash))
            return BadRequest(new { message = "Current password is incorrect" });

        user.PasswordHash = HashPassword(request.NewPassword);
        await _context.SaveChangesAsync();

        return Ok(new { message = "Password changed successfully" });
    }

    // Helper methods
    private Guid? GetCurrentUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    private string GenerateAccessToken(User user)
    {
        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(_configuration["Jwt:Secret"] ?? "YourSuperSecretKeyThatIsAtLeast32CharactersLong!"));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new(ClaimTypes.Role, user.Role.ToString()),
            new("role", user.Role.ToString())
        };

        if (user.TenantId.HasValue)
            claims.Add(new Claim("tenant_id", user.TenantId.Value.ToString()));

        if (user.BranchId.HasValue)
            claims.Add(new Claim("branch_id", user.BranchId.Value.ToString()));

        var token = new JwtSecurityToken(
            issuer: _configuration["Jwt:Issuer"] ?? "UniversalPos",
            audience: _configuration["Jwt:Audience"] ?? "UniversalPosApi",
            claims: claims,
            expires: DateTime.UtcNow.AddHours(1),
            signingCredentials: credentials
        );

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static string GenerateRefreshToken()
    {
        var randomBytes = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomBytes);
        return Convert.ToBase64String(randomBytes);
    }

    private static string HashPassword(string password)
    {
        return BCrypt.Net.BCrypt.HashPassword(password, BCrypt.Net.BCrypt.GenerateSalt(12));
    }

    private static bool VerifyPassword(string password, string hash)
    {
        return BCrypt.Net.BCrypt.Verify(password, hash);
    }
}
