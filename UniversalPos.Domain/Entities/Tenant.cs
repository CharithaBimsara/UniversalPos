namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class Tenant : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? BusinessName { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
    public string? LogoUrl { get; set; }
    
    // Subscription
    public Guid PlanId { get; set; }
    public DateTime PlanStartDate { get; set; } = DateTime.UtcNow;
    public DateTime? PlanEndDate { get; set; }
    public bool IsTrialActive { get; set; } = true;
    public DateTime? TrialEndDate { get; set; }
    
    // Status
    public bool IsActive { get; set; } = true;
    public string? ConnectionString { get; set; }
    
    // Settings stored as JSON
    public string? SettingsJson { get; set; }
    
    // Receipt settings
    public string? ReceiptHeader { get; set; }
    public string? ReceiptFooter { get; set; }
    public string? TaxNumber { get; set; }
    
    // Currency & locale
    public string Currency { get; set; } = "USD";
    public string CurrencySymbol { get; set; } = "$";
    public string Timezone { get; set; } = "UTC";
    
    // Navigation properties
    public SubscriptionPlan Plan { get; set; } = null!;
    public ICollection<Branch> Branches { get; set; } = new List<Branch>();
    public ICollection<User> Users { get; set; } = new List<User>();
    
    // Helper properties
    public bool IsTrialExpired => IsTrialActive && TrialEndDate.HasValue && TrialEndDate < DateTime.UtcNow;
    public bool IsPlanExpired => PlanEndDate.HasValue && PlanEndDate < DateTime.UtcNow;
}
