namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class Customer : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Mobile { get; set; }
    public string? Address { get; set; }
    public string? City { get; set; }
    public string? Country { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? Notes { get; set; }
    
    // Loyalty
    public int LoyaltyPoints { get; set; } = 0;
    public string? LoyaltyTier { get; set; } // Bronze, Silver, Gold, Platinum
    
    // Credit
    public decimal StoreCredit { get; set; } = 0;
    public decimal CreditLimit { get; set; } = 0;
    public decimal OutstandingBalance { get; set; } = 0;
    
    // Statistics
    public decimal TotalSpent { get; set; } = 0;
    public int TotalOrders { get; set; } = 0;
    public DateTime? LastOrderDate { get; set; }
    
    public bool IsActive { get; set; } = true;
    
    // Navigation properties
    public ICollection<Order> Orders { get; set; } = new List<Order>();
    public ICollection<LoyaltyTransaction> LoyaltyTransactions { get; set; } = new List<LoyaltyTransaction>();
}
