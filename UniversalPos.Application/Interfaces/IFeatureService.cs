namespace UniversalPos.Application.Interfaces;

/// <summary>
/// Service to check if features are enabled based on subscription plan
/// </summary>
public interface IFeatureService
{
    /// <summary>
    /// Check if the current tenant has access to reports
    /// </summary>
    Task<bool> HasReportsAsync();
    
    /// <summary>
    /// Check if the current tenant has access to advanced inventory
    /// </summary>
    Task<bool> HasAdvancedInventoryAsync();
    
    /// <summary>
    /// Check if the current tenant can have multiple branches
    /// </summary>
    Task<bool> HasMultipleBranchesAsync();
    
    /// <summary>
    /// Check if the current tenant has customer management
    /// </summary>
    Task<bool> HasCustomerManagementAsync();
    
    /// <summary>
    /// Check if the current tenant has supplier management
    /// </summary>
    Task<bool> HasSupplierManagementAsync();
    
    /// <summary>
    /// Check if the current tenant has purchase orders
    /// </summary>
    Task<bool> HasPurchaseOrdersAsync();
    
    /// <summary>
    /// Check if the current tenant has expense tracking
    /// </summary>
    Task<bool> HasExpenseTrackingAsync();
    
    /// <summary>
    /// Check if the current tenant has API access
    /// </summary>
    Task<bool> HasApiAccessAsync();
    
    /// <summary>
    /// Check resource limits - returns remaining count or -1 if unlimited
    /// </summary>
    Task<int> GetRemainingUsersAsync();
    Task<int> GetRemainingBranchesAsync();
    Task<int> GetRemainingProductsAsync();
    
    /// <summary>
    /// Check if adding a new resource would exceed limits
    /// </summary>
    Task<(bool Allowed, string? Message)> CanAddUserAsync();
    Task<(bool Allowed, string? Message)> CanAddBranchAsync();
    Task<(bool Allowed, string? Message)> CanAddProductAsync();
    
    /// <summary>
    /// Get all features for the current tenant (for UI display)
    /// </summary>
    Task<FeatureSet?> GetFeaturesAsync();
}

/// <summary>
/// Feature set for a subscription plan
/// </summary>
public record FeatureSet(
    // Resource Limits
    int MaxUsers,
    int MaxBranches,
    int MaxProducts,
    int MaxOrdersPerMonth,
    int CurrentUsers,
    int CurrentBranches,
    int CurrentProducts,
    
    // Feature Flags
    bool HasReports,
    bool HasAdvancedInventory,
    bool HasMultipleBranches,
    bool HasCustomerManagement,
    bool HasSupplierManagement,
    bool HasPurchaseOrders,
    bool HasExpenseTracking,
    bool HasApiAccess,
    bool HasBarcodeScanner,
    bool HasReceiptPrinting,
    bool HasEmailSupport,
    bool HasPhoneSupport,
    bool HasPrioritySupport,
    
    // Plan Info
    string PlanName,
    bool IsTrialActive,
    DateTime? TrialEndsAt
);
