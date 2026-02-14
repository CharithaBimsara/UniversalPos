namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a supplier/vendor in the system
/// </summary>
public class Supplier : BaseEntity
{
    public required string Name { get; set; }
    public string? ContactPerson { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public string? TaxNumber { get; set; }
    public string? BankAccount { get; set; }
    public string? Notes { get; set; }
    public decimal Balance { get; set; } = 0; // Amount owed to supplier
    public bool IsActive { get; set; } = true;
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
    public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; } = new List<PurchaseOrder>();
}
