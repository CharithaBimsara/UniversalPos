namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a tax rate configuration
/// </summary>
public class TaxRate : BaseEntity
{
    public required string Name { get; set; }
    public required string Code { get; set; } // e.g., "VAT", "GST", "SALES_TAX"
    public decimal Rate { get; set; } // Percentage
    public bool IsDefault { get; set; } = false;
    public bool IsInclusive { get; set; } = true; // Tax included in price
    public bool IsActive { get; set; } = true;
    
    // Optional category-specific rates
    public List<Guid>? ApplicableCategoryIds { get; set; }
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
}
