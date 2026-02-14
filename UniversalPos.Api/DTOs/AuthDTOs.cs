namespace UniversalPos.Api.DTOs;

using System.ComponentModel.DataAnnotations;
using UniversalPos.Domain.Entities;

// ===== Authentication DTOs =====

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password
);

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required] string Name,
    string? Phone
);

public record RefreshTokenRequest(
    [Required] string RefreshToken
);

public record ChangePasswordRequest(
    [Required] string CurrentPassword,
    [Required, MinLength(6)] string NewPassword
);

public record ForgotPasswordRequest(
    [Required, EmailAddress] string Email
);

public record ResetPasswordRequest(
    [Required] string Token,
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string NewPassword
);

public record AuthResponse(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserDto User
);

// ===== User DTOs =====

public record UserDto(
    Guid Id,
    string Email,
    string Name,
    string? Phone,
    string Role,
    Guid? TenantId,
    string? TenantName,
    Guid? BranchId,
    string? BranchName,
    bool IsActive,
    DateTime? LastLoginAt,
    DateTime CreatedAt
);

public record CreateUserRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(6)] string Password,
    [Required] string Name,
    string? Phone,
    [Required] string Role,  // SuperAdmin, Admin, Manager, Cashier, Viewer
    Guid? BranchId
);

public record UpdateUserRequest(
    [Required] string Name,
    string? Phone,
    [Required] string Role,
    Guid? BranchId,
    bool IsActive
);

// ===== Enhanced Subscription Plan DTOs =====

public record SubscriptionPlanDto(
    Guid Id,
    string Name,
    string? Description,
    decimal MonthlyPrice,
    decimal YearlyPrice,
    string Currency,
    int MaxUsers,
    int MaxBranches,
    int MaxProducts,
    int MaxOrdersPerMonth,
    int TrialDays,
    bool IsActive,
    int SortOrder,
    // Feature flags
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
    string FeaturesJson,
    DateTime CreatedAt
);

public record CreateSubscriptionPlanRequest(
    [Required] string Name,
    string? Description,
    decimal MonthlyPrice,
    decimal YearlyPrice,
    string Currency = "USD",
    int MaxUsers = 5,
    int MaxBranches = 1,
    int MaxProducts = 100,
    int MaxOrdersPerMonth = 1000,
    int TrialDays = 14,
    bool IsActive = true,
    int SortOrder = 0,
    bool HasReports = false,
    bool HasAdvancedInventory = false,
    bool HasMultipleBranches = false,
    bool HasCustomerManagement = true,
    bool HasSupplierManagement = false,
    bool HasPurchaseOrders = false,
    bool HasExpenseTracking = false,
    bool HasApiAccess = false,
    bool HasBarcodeScanner = true,
    bool HasReceiptPrinting = true,
    bool HasEmailSupport = true,
    bool HasPhoneSupport = false,
    bool HasPrioritySupport = false,
    string FeaturesJson = "{}"
);

public record UpdateSubscriptionPlanRequest(
    [Required] string Name,
    string? Description,
    decimal MonthlyPrice,
    decimal YearlyPrice,
    string Currency,
    int MaxUsers,
    int MaxBranches,
    int MaxProducts,
    int MaxOrdersPerMonth,
    int TrialDays,
    bool IsActive,
    int SortOrder,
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
    string FeaturesJson
);

// ===== Enhanced Tenant DTOs =====

public record TenantDetailDto(
    Guid Id,
    string Name,
    string? BusinessName,
    string? Email,
    string? Phone,
    string? Address,
    string? LogoUrl,
    Guid PlanId,
    string PlanName,
    DateTime PlanStartDate,
    DateTime? PlanEndDate,
    bool IsTrialActive,
    DateTime? TrialEndDate,
    bool IsActive,
    string? ReceiptHeader,
    string? ReceiptFooter,
    string? TaxNumber,
    string Currency,
    string CurrencySymbol,
    string Timezone,
    int BranchCount,
    int UserCount,
    int ProductCount,
    DateTime CreatedAt
);

public record CreateTenantWithAdminRequest(
    // Tenant info
    [Required] string Name,
    string? BusinessName,
    [Required, EmailAddress] string Email,
    string? Phone,
    string? Address,
    [Required] Guid PlanId,
    // Admin user info
    [Required, MinLength(6)] string AdminPassword,
    [Required] string AdminName,
    string? AdminPhone
);

public record UpdateTenantRequest(
    [Required] string Name,
    string? BusinessName,
    string? Email,
    string? Phone,
    string? Address,
    string? LogoUrl,
    string? ReceiptHeader,
    string? ReceiptFooter,
    string? TaxNumber,
    string Currency,
    string CurrencySymbol,
    string Timezone,
    bool IsActive
);

public record UpgradePlanRequest(
    [Required] Guid NewPlanId,
    bool IsYearly = false
);

// ===== Report DTOs =====

public record DashboardStatsDto(
    // Sales
    decimal TodaySales,
    decimal WeekSales,
    decimal MonthSales,
    decimal YearSales,
    // Orders
    int TodayOrders,
    int WeekOrders,
    int MonthOrders,
    int PendingOrders,
    // Inventory
    int TotalProducts,
    int TotalVariants,
    int LowStockCount,
    int OutOfStockCount,
    // People
    int TotalCustomers,
    int NewCustomersThisMonth
);

public record SalesReportDto(
    DateTime Date,
    decimal TotalSales,
    int OrderCount,
    decimal AverageOrderValue,
    int ItemsSold
);

public record TopProductDto(
    Guid ProductId,
    string ProductName,
    Guid VariantId,
    string VariantName,
    int QuantitySold,
    decimal Revenue
);

public record SalesByBranchDto(
    Guid BranchId,
    string BranchName,
    decimal TotalSales,
    int OrderCount
);

public record SalesByPaymentMethodDto(
    string PaymentMethod,
    decimal TotalSales,
    int TransactionCount
);

// ===== Mapping Extensions =====

public static class AuthDtoExtensions
{
    public static UserDto ToDto(this User user) => new(
        user.Id,
        user.Email,
        user.Name,
        user.Phone,
        user.Role.ToString(),
        user.TenantId,
        user.Tenant?.Name,
        user.BranchId,
        user.Branch?.Name,
        user.IsActive,
        user.LastLoginAt,
        user.CreatedAt
    );

    public static SubscriptionPlanDto ToDto(this SubscriptionPlan plan) => new(
        plan.Id,
        plan.Name,
        plan.Description,
        plan.MonthlyPrice,
        plan.YearlyPrice,
        plan.Currency,
        plan.MaxUsers,
        plan.MaxBranches,
        plan.MaxProducts,
        plan.MaxOrdersPerMonth,
        plan.TrialDays,
        plan.IsActive,
        plan.SortOrder,
        plan.HasReports,
        plan.HasAdvancedInventory,
        plan.HasMultipleBranches,
        plan.HasCustomerManagement,
        plan.HasSupplierManagement,
        plan.HasPurchaseOrders,
        plan.HasExpenseTracking,
        plan.HasApiAccess,
        plan.HasBarcodeScanner,
        plan.HasReceiptPrinting,
        plan.HasEmailSupport,
        plan.HasPhoneSupport,
        plan.HasPrioritySupport,
        plan.FeaturesJson,
        plan.CreatedAt
    );
}
