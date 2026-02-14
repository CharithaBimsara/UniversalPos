namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class OrderItem : TenantEntity
{
    public Guid OrderId { get; set; }
    public Guid VariantId { get; set; }
    public int Qty { get; set; }
    public decimal Price { get; set; }
    public decimal Total { get; set; }
    
    // Navigation properties
    public Order Order { get; set; } = null!;
    public ProductVariant Variant { get; set; } = null!;
}
