namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a payment against an order
/// </summary>
public class Payment : BaseEntity
{
    public decimal Amount { get; set; }
    public PaymentMethodType Method { get; set; }
    public string? Reference { get; set; } // Transaction reference
    public PaymentStatus Status { get; set; } = PaymentStatus.Completed;
    public string? Notes { get; set; }
    
    // Navigation
    public Guid OrderId { get; set; }
    public virtual Order? Order { get; set; }
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
    public Guid? ProcessedByUserId { get; set; }
    public virtual User? ProcessedBy { get; set; }
}

public enum PaymentStatus
{
    Pending,
    Completed,
    Failed,
    Refunded,
    Cancelled
}
