namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a loyalty points transaction
/// </summary>
public class LoyaltyTransaction : BaseEntity
{
    public LoyaltyTransactionType Type { get; set; }
    public int Points { get; set; }
    public int BalanceAfter { get; set; }
    public string? Description { get; set; }
    public DateTime? ExpiryDate { get; set; }
    
    // Navigation
    public Guid CustomerId { get; set; }
    public virtual Customer? Customer { get; set; }
    public Guid? OrderId { get; set; }
    public virtual Order? Order { get; set; }
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
}

public enum LoyaltyTransactionType
{
    Earned,
    Redeemed,
    Expired,
    Adjusted,
    Bonus,
    Refunded
}
