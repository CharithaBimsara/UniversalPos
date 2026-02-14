namespace UniversalPos.Infrastructure.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using UniversalPos.Application.Interfaces;
using UniversalPos.Infrastructure.Persistence;

/// <summary>
/// Service to check subscription features for the current tenant
/// </summary>
public class FeatureService : IFeatureService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public FeatureService(
        ApplicationDbContext context,
        ICurrentTenantService tenantService,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _tenantService = tenantService;
        _httpContextAccessor = httpContextAccessor;
    }

    private async Task<(Domain.Entities.Tenant? Tenant, Domain.Entities.SubscriptionPlan? Plan)> GetTenantWithPlanAsync()
    {
        if (_tenantService.TenantId == null) return (null, null);

        var tenant = await _context.Tenants
            .Include(t => t.Plan)
            .FirstOrDefaultAsync(t => t.Id == _tenantService.TenantId.Value);

        return (tenant, tenant?.Plan);
    }

    public async Task<bool> HasReportsAsync()
    {
        var (_, plan) = await GetTenantWithPlanAsync();
        return plan?.HasReports ?? false;
    }

    public async Task<bool> HasAdvancedInventoryAsync()
    {
        var (_, plan) = await GetTenantWithPlanAsync();
        return plan?.HasAdvancedInventory ?? false;
    }

    public async Task<bool> HasMultipleBranchesAsync()
    {
        var (_, plan) = await GetTenantWithPlanAsync();
        return plan?.HasMultipleBranches ?? false;
    }

    public async Task<bool> HasCustomerManagementAsync()
    {
        var (_, plan) = await GetTenantWithPlanAsync();
        return plan?.HasCustomerManagement ?? true; // Default enabled
    }

    public async Task<bool> HasSupplierManagementAsync()
    {
        var (_, plan) = await GetTenantWithPlanAsync();
        return plan?.HasSupplierManagement ?? false;
    }

    public async Task<bool> HasPurchaseOrdersAsync()
    {
        var (_, plan) = await GetTenantWithPlanAsync();
        return plan?.HasPurchaseOrders ?? false;
    }

    public async Task<bool> HasExpenseTrackingAsync()
    {
        var (_, plan) = await GetTenantWithPlanAsync();
        return plan?.HasExpenseTracking ?? false;
    }

    public async Task<bool> HasApiAccessAsync()
    {
        var (_, plan) = await GetTenantWithPlanAsync();
        return plan?.HasApiAccess ?? false;
    }

    public async Task<int> GetRemainingUsersAsync()
    {
        var (tenant, plan) = await GetTenantWithPlanAsync();
        if (tenant == null || plan == null) return 0;

        var currentCount = await _context.Users.CountAsync(u => u.TenantId == tenant.Id);
        return Math.Max(0, plan.MaxUsers - currentCount);
    }

    public async Task<int> GetRemainingBranchesAsync()
    {
        var (tenant, plan) = await GetTenantWithPlanAsync();
        if (tenant == null || plan == null) return 0;

        var currentCount = await _context.Branches.CountAsync(b => b.TenantId == tenant.Id);
        return Math.Max(0, plan.MaxBranches - currentCount);
    }

    public async Task<int> GetRemainingProductsAsync()
    {
        var (tenant, plan) = await GetTenantWithPlanAsync();
        if (tenant == null || plan == null) return 0;

        var currentCount = await _context.Products.CountAsync(p => p.TenantId == tenant.Id);
        return Math.Max(0, plan.MaxProducts - currentCount);
    }

    public async Task<(bool Allowed, string? Message)> CanAddUserAsync()
    {
        var remaining = await GetRemainingUsersAsync();
        if (remaining > 0) return (true, null);
        
        var (_, plan) = await GetTenantWithPlanAsync();
        return (false, $"User limit reached. Your {plan?.Name ?? "plan"} allows {plan?.MaxUsers ?? 0} users. Please upgrade to add more users.");
    }

    public async Task<(bool Allowed, string? Message)> CanAddBranchAsync()
    {
        var (tenant, plan) = await GetTenantWithPlanAsync();
        if (tenant == null || plan == null) return (false, "Tenant not found");

        if (!plan.HasMultipleBranches)
        {
            var currentCount = await _context.Branches.CountAsync(b => b.TenantId == tenant.Id);
            if (currentCount >= 1)
                return (false, $"Your {plan.Name} plan does not support multiple branches. Please upgrade to add more branches.");
        }

        var remaining = await GetRemainingBranchesAsync();
        if (remaining > 0) return (true, null);
        
        return (false, $"Branch limit reached. Your {plan.Name} allows {plan.MaxBranches} branches. Please upgrade to add more.");
    }

    public async Task<(bool Allowed, string? Message)> CanAddProductAsync()
    {
        var remaining = await GetRemainingProductsAsync();
        if (remaining > 0) return (true, null);
        
        var (_, plan) = await GetTenantWithPlanAsync();
        return (false, $"Product limit reached. Your {plan?.Name ?? "plan"} allows {plan?.MaxProducts ?? 0} products. Please upgrade to add more.");
    }

    public async Task<FeatureSet?> GetFeaturesAsync()
    {
        var (tenant, plan) = await GetTenantWithPlanAsync();
        if (tenant == null || plan == null) return null;

        var currentUsers = await _context.Users.CountAsync(u => u.TenantId == tenant.Id);
        var currentBranches = await _context.Branches.CountAsync(b => b.TenantId == tenant.Id);
        var currentProducts = await _context.Products.CountAsync(p => p.TenantId == tenant.Id);

        DateTime? trialEndsAt = null;
        if (tenant.IsTrialActive && tenant.TrialEndDate.HasValue)
        {
            trialEndsAt = tenant.TrialEndDate;
        }

        return new FeatureSet(
            MaxUsers: plan.MaxUsers,
            MaxBranches: plan.MaxBranches,
            MaxProducts: plan.MaxProducts,
            MaxOrdersPerMonth: plan.MaxOrdersPerMonth,
            CurrentUsers: currentUsers,
            CurrentBranches: currentBranches,
            CurrentProducts: currentProducts,
            HasReports: plan.HasReports,
            HasAdvancedInventory: plan.HasAdvancedInventory,
            HasMultipleBranches: plan.HasMultipleBranches,
            HasCustomerManagement: plan.HasCustomerManagement,
            HasSupplierManagement: plan.HasSupplierManagement,
            HasPurchaseOrders: plan.HasPurchaseOrders,
            HasExpenseTracking: plan.HasExpenseTracking,
            HasApiAccess: plan.HasApiAccess,
            HasBarcodeScanner: plan.HasBarcodeScanner,
            HasReceiptPrinting: plan.HasReceiptPrinting,
            HasEmailSupport: plan.HasEmailSupport,
            HasPhoneSupport: plan.HasPhoneSupport,
            HasPrioritySupport: plan.HasPrioritySupport,
            PlanName: plan.Name,
            IsTrialActive: tenant.IsTrialActive,
            TrialEndsAt: trialEndsAt
        );
    }
}
