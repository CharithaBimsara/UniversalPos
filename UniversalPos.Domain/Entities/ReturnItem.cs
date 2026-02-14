namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents an item in a return
/// </summary>
public class ReturnItem : BaseEntity
{
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Reason { get; set; }
    public ItemCondition Condition { get; set; } = ItemCondition.Good;
    
    // Navigation
    public Guid ReturnId { get; set; }
    public virtual Return? Return { get; set; }
    public Guid OrderItemId { get; set; }
    public virtual OrderItem? OrderItem { get; set; }
    public Guid ProductId { get; set; }
    public virtual Product? Product { get; set; }
    public Guid? VariantId { get; set; }
    public virtual ProductVariant? Variant { get; set; }
}

public enum ItemCondition
{
    Good,
    Damaged,
    Defective,
    Opened,
    Expired
}
