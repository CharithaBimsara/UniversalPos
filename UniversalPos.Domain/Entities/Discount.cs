namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a discount or promotion
/// </summary>
public class Discount : BaseEntity
{
    public required string Name { get; set; }
    public required string Code { get; set; }
    public string? Description { get; set; }
    public DiscountType Type { get; set; }
    public decimal Value { get; set; } // Percentage or fixed amount
    public decimal? MinOrderAmount { get; set; }
    public decimal? MaxDiscountAmount { get; set; }
    public int? MaxUsageCount { get; set; } // Total times it can be used
    public int? MaxUsagePerCustomer { get; set; }
    public int UsageCount { get; set; } = 0;
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public bool IsActive { get; set; } = true;
    public bool AppliesToAllProducts { get; set; } = true;
    
    // Specific targeting
    public List<Guid>? ApplicableProductIds { get; set; }
    public List<Guid>? ApplicableCategoryIds { get; set; }
    public List<Guid>? ApplicableCustomerIds { get; set; }
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
}

public enum DiscountType
{
    Percentage,
    FixedAmount,
    BuyXGetY,
    FreeShipping
}
