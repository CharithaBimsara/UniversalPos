namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class Branch : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Location { get; set; }
    
    // Navigation properties
    public Tenant Tenant { get; set; } = null!;
    public ICollection<Stock> Stocks { get; set; } = new List<Stock>();
    public ICollection<Order> Orders { get; set; } = new List<Order>();
}
