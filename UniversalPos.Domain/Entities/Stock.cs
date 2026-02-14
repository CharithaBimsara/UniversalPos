namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class Stock : TenantEntity
{
    public Guid BranchId { get; set; }
    public Guid VariantId { get; set; }
    public int Quantity { get; set; }
    
    // Navigation properties
    public Branch Branch { get; set; } = null!;
    public ProductVariant Variant { get; set; } = null!;
}
