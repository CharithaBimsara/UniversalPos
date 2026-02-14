namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a cashier shift / cash register session
/// </summary>
public class Shift : BaseEntity
{
    public required string ShiftNumber { get; set; }
    public DateTime StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public ShiftStatus Status { get; set; } = ShiftStatus.Open;
    
    // Opening amounts
    public decimal OpeningCash { get; set; }
    public string? OpeningNotes { get; set; }
    
    // Closing amounts
    public decimal? ClosingCash { get; set; }
    public decimal? ExpectedCash { get; set; }
    public decimal? CashDifference { get; set; }
    public string? ClosingNotes { get; set; }
    
    // Totals calculated during shift
    public decimal TotalSales { get; set; } = 0;
    public decimal TotalRefunds { get; set; } = 0;
    public int TotalTransactions { get; set; } = 0;
    
    // Payment breakdown
    public decimal CashSales { get; set; } = 0;
    public decimal CardSales { get; set; } = 0;
    public decimal OtherSales { get; set; } = 0;
    
    // Payouts/Expenses during shift
    public decimal CashPaidOut { get; set; } = 0;
    public decimal CashReceived { get; set; } = 0;
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
    public Guid BranchId { get; set; }
    public virtual Branch? Branch { get; set; }
    public Guid UserId { get; set; }
    public virtual User? User { get; set; }
}

public enum ShiftStatus
{
    Open,
    Closed,
    Suspended
}
