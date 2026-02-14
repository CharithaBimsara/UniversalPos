namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents an audit log entry for tracking changes
/// </summary>
public class AuditLog : BaseEntity
{
    public required string Action { get; set; } // CREATE, UPDATE, DELETE, LOGIN, LOGOUT, etc.
    public required string EntityType { get; set; } // Order, Product, User, etc.
    public Guid? EntityId { get; set; }
    public string? OldValues { get; set; } // JSON of old values
    public string? NewValues { get; set; } // JSON of new values
    public string? Description { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    
    // Navigation
    public Guid? TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
    public Guid? UserId { get; set; }
    public virtual User? User { get; set; }
}
