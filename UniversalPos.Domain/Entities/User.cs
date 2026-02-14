namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// User roles in the system
/// </summary>
public enum UserRole
{
    SuperAdmin = 0,  // Platform owner - manages all tenants
    Admin = 1,       // Tenant admin - manages their business
    Manager = 2,     // Branch manager - limited admin access
    Cashier = 3,     // POS operator - sales only
    Viewer = 4       // Read-only access
}

/// <summary>
/// User entity for authentication and authorization
/// </summary>
public class User : BaseEntity
{
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Phone { get; set; }
    
    // Role-based access
    public UserRole Role { get; set; } = UserRole.Cashier;
    
    // Tenant association (null for SuperAdmin)
    public Guid? TenantId { get; set; }
    public Tenant? Tenant { get; set; }
    
    // Branch association (for branch-specific users)
    public Guid? BranchId { get; set; }
    public Branch? Branch { get; set; }
    
    // Account status
    public bool IsActive { get; set; } = true;
    public DateTime? LastLoginAt { get; set; }
    public int FailedLoginAttempts { get; set; } = 0;
    public DateTime? LockoutEndAt { get; set; }
    
    // Refresh tokens
    public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
    
    // Helper properties
    public bool IsSuperAdmin => Role == UserRole.SuperAdmin;
    public bool IsAdmin => Role == UserRole.Admin || Role == UserRole.SuperAdmin;
    public bool IsManager => Role == UserRole.Manager || IsAdmin;
    public bool CanManageProducts => IsManager;
    public bool CanManageUsers => IsAdmin;
    public bool CanViewReports => Role != UserRole.Cashier && Role != UserRole.Viewer;
    public bool IsLockedOut => LockoutEndAt.HasValue && LockoutEndAt > DateTime.UtcNow;
}

/// <summary>
/// Refresh token for JWT authentication
/// </summary>
public class RefreshToken : BaseEntity
{
    public Guid UserId { get; set; }
    public User User { get; set; } = null!;
    
    public string Token { get; set; } = string.Empty;
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
    public string? ReplacedByToken { get; set; }
    public string? ReasonRevoked { get; set; }
    
    public bool IsExpired => DateTime.UtcNow >= ExpiresAt;
    public bool IsRevoked => RevokedAt != null;
    public bool IsActive => !IsRevoked && !IsExpired;
}
