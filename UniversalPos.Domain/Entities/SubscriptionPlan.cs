namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class SubscriptionPlan : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    
    // Pricing
    public decimal MonthlyPrice { get; set; }
    public decimal YearlyPrice { get; set; }
    public string Currency { get; set; } = "USD";
    
    // Resource Limits
    public int MaxUsers { get; set; } = 5;
    public int MaxBranches { get; set; } = 1;
    public int MaxProducts { get; set; } = 100;
    public int MaxOrdersPerMonth { get; set; } = 1000;
    
    // Feature Flags (stored as JSON for flexibility)
    public string FeaturesJson { get; set; } = "{}";
    
    // Trial & Status
    public int TrialDays { get; set; } = 14;
    public bool IsActive { get; set; } = true;
    public int SortOrder { get; set; } = 0;
    
    // Features (individual flags for common checks)
    public bool HasReports { get; set; } = false;
    public bool HasAdvancedInventory { get; set; } = false;
    public bool HasMultipleBranches { get; set; } = false;
    public bool HasCustomerManagement { get; set; } = true;
    public bool HasSupplierManagement { get; set; } = false;
    public bool HasPurchaseOrders { get; set; } = false;
    public bool HasExpenseTracking { get; set; } = false;
    public bool HasApiAccess { get; set; } = false;
    public bool HasBarcodeScanner { get; set; } = true;
    public bool HasReceiptPrinting { get; set; } = true;
    public bool HasEmailSupport { get; set; } = true;
    public bool HasPhoneSupport { get; set; } = false;
    public bool HasPrioritySupport { get; set; } = false;
}
