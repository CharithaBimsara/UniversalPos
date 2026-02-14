namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class Order : TenantEntity
{
    public Guid BranchId { get; set; }
    public Guid? CustomerId { get; set; }
    public string OrderNumber { get; set; } = string.Empty;
    public decimal TotalAmount { get; set; }
    public string PaymentMethod { get; set; } = "Cash";
    public string Status { get; set; } = "Pending";
    
    // Navigation properties
    public Branch Branch { get; set; } = null!;
    public Customer? Customer { get; set; }
    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
}
