namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a return/refund transaction
/// </summary>
public class Return : BaseEntity
{
    public required string ReturnNumber { get; set; }
    public DateTime ReturnDate { get; set; } = DateTime.UtcNow;
    public ReturnStatus Status { get; set; } = ReturnStatus.Pending;
    public ReturnType Type { get; set; } = ReturnType.Refund;
    public required string Reason { get; set; }
    public string? Notes { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal RefundedAmount { get; set; } = 0;
    public bool RestockItems { get; set; } = true;
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
    public Guid BranchId { get; set; }
    public virtual Branch? Branch { get; set; }
    public Guid OrderId { get; set; }
    public virtual Order? Order { get; set; }
    public Guid? CustomerId { get; set; }
    public virtual Customer? Customer { get; set; }
    public Guid? ProcessedByUserId { get; set; }
    public virtual User? ProcessedBy { get; set; }
    public virtual ICollection<ReturnItem> Items { get; set; } = new List<ReturnItem>();
}

public enum ReturnStatus
{
    Pending,
    Approved,
    Rejected,
    Completed,
    Cancelled
}

public enum ReturnType
{
    Refund,
    Exchange,
    StoreCredit
}
