namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents an item in a purchase order
/// </summary>
public class PurchaseOrderItem : BaseEntity
{
    public int Quantity { get; set; }
    public int ReceivedQuantity { get; set; } = 0;
    public decimal UnitCost { get; set; }
    public decimal TotalCost { get; set; }
    
    // Navigation
    public Guid PurchaseOrderId { get; set; }
    public virtual PurchaseOrder? PurchaseOrder { get; set; }
    public Guid ProductId { get; set; }
    public virtual Product? Product { get; set; }
    public Guid? VariantId { get; set; }
    public virtual ProductVariant? Variant { get; set; }
}
