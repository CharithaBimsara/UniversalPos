namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a loyalty program configuration
/// </summary>
public class LoyaltyProgram : BaseEntity
{
    public required string Name { get; set; }
    public string? Description { get; set; }
    public decimal PointsPerCurrencyUnit { get; set; } = 1; // Points earned per $1 spent
    public decimal RedemptionRate { get; set; } = 100; // Points needed per $1 redemption
    public int? MinPointsForRedemption { get; set; } = 100;
    public DateTime? ExpiryDays { get; set; } // Points expire after X days
    public bool IsActive { get; set; } = true;
    
    // Tier configuration (JSON)
    public string? TiersConfiguration { get; set; }
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
}
