namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a business expense
/// </summary>
public class Expense : BaseEntity
{
    public required string Title { get; set; }
    public string? Description { get; set; }
    public ExpenseCategory Category { get; set; }
    public decimal Amount { get; set; }
    public DateTime ExpenseDate { get; set; } = DateTime.UtcNow;
    public string? ReceiptNumber { get; set; }
    public string? ReceiptImage { get; set; } // URL to receipt image
    public PaymentMethodType PaymentMethod { get; set; } = PaymentMethodType.Cash;
    public string? PaymentReference { get; set; }
    public ExpenseStatus Status { get; set; } = ExpenseStatus.Pending;
    public string? ApprovalNotes { get; set; }
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
    public Guid BranchId { get; set; }
    public virtual Branch? Branch { get; set; }
    public Guid CreatedByUserId { get; set; }
    public virtual User? CreatedBy { get; set; }
    public Guid? ApprovedByUserId { get; set; }
    public virtual User? ApprovedBy { get; set; }
}

public enum ExpenseCategory
{
    Rent,
    Utilities,
    Salaries,
    Supplies,
    Marketing,
    Maintenance,
    Transportation,
    Taxes,
    Insurance,
    Equipment,
    Inventory,
    Other
}

public enum ExpenseStatus
{
    Pending,
    Approved,
    Rejected,
    Paid
}
