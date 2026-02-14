namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a purchase order from a supplier
/// </summary>
public class PurchaseOrder : BaseEntity
{
    public required string OrderNumber { get; set; }
    public DateTime OrderDate { get; set; } = DateTime.UtcNow;
    public DateTime? ExpectedDeliveryDate { get; set; }
    public DateTime? ReceivedDate { get; set; }
    public PurchaseOrderStatus Status { get; set; } = PurchaseOrderStatus.Draft;
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal ShippingCost { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Notes { get; set; }
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
    public Guid SupplierId { get; set; }
    public virtual Supplier? Supplier { get; set; }
    public Guid BranchId { get; set; }
    public virtual Branch? Branch { get; set; }
    public Guid? CreatedByUserId { get; set; }
    public virtual User? CreatedBy { get; set; }
    public virtual ICollection<PurchaseOrderItem> Items { get; set; } = new List<PurchaseOrderItem>();
}

public enum PurchaseOrderStatus
{
    Draft,
    Submitted,
    Approved,
    Ordered,
    PartiallyReceived,
    Received,
    Cancelled
}
