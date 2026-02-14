namespace UniversalPos.Api.Filters;

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using UniversalPos.Application.Interfaces;

/// <summary>
/// Feature types that can be checked
/// </summary>
public enum Feature
{
    Reports,
    AdvancedInventory,
    MultipleBranches,
    CustomerManagement,
    SupplierManagement,
    PurchaseOrders,
    ExpenseTracking,
    ApiAccess,
    BarcodeScanner,
    ReceiptPrinting
}

/// <summary>
/// Attribute to require a specific feature from the tenant's subscription plan
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true)]
public class RequireFeatureAttribute : Attribute, IAsyncActionFilter
{
    private readonly Feature _feature;

    public RequireFeatureAttribute(Feature feature)
    {
        _feature = feature;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var featureService = context.HttpContext.RequestServices.GetRequiredService<IFeatureService>();
        var features = await featureService.GetFeaturesAsync();

        if (features == null)
        {
            context.Result = new ObjectResult(new { error = "Unable to determine subscription features" })
            {
                StatusCode = 403
            };
            return;
        }

        var hasFeature = _feature switch
        {
            Feature.Reports => features.HasReports,
            Feature.AdvancedInventory => features.HasAdvancedInventory,
            Feature.MultipleBranches => features.HasMultipleBranches,
            Feature.CustomerManagement => features.HasCustomerManagement,
            Feature.SupplierManagement => features.HasSupplierManagement,
            Feature.PurchaseOrders => features.HasPurchaseOrders,
            Feature.ExpenseTracking => features.HasExpenseTracking,
            Feature.ApiAccess => features.HasApiAccess,
            Feature.BarcodeScanner => features.HasBarcodeScanner,
            Feature.ReceiptPrinting => features.HasReceiptPrinting,
            _ => false
        };

        if (!hasFeature)
        {
            context.Result = new ObjectResult(new 
            { 
                error = $"Your subscription plan does not include the '{_feature}' feature",
                requiredFeature = _feature.ToString(),
                currentPlan = features.PlanName,
                upgradeRequired = true
            })
            {
                StatusCode = 403
            };
            return;
        }

        await next();
    }
}

/// <summary>
/// Attribute to check if tenant can add more of a resource (users, branches, products)
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class CheckLimitAttribute : Attribute, IAsyncActionFilter
{
    private readonly LimitType _limitType;

    public CheckLimitAttribute(LimitType limitType)
    {
        _limitType = limitType;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var featureService = context.HttpContext.RequestServices.GetRequiredService<IFeatureService>();

        var (allowed, message) = _limitType switch
        {
            LimitType.User => await featureService.CanAddUserAsync(),
            LimitType.Branch => await featureService.CanAddBranchAsync(),
            LimitType.Product => await featureService.CanAddProductAsync(),
            _ => (true, (string?)null)
        };

        if (!allowed)
        {
            var features = await featureService.GetFeaturesAsync();
            var (current, max) = _limitType switch
            {
                LimitType.User => (features?.CurrentUsers ?? 0, features?.MaxUsers ?? 0),
                LimitType.Branch => (features?.CurrentBranches ?? 0, features?.MaxBranches ?? 0),
                LimitType.Product => (features?.CurrentProducts ?? 0, features?.MaxProducts ?? 0),
                _ => (0, 0)
            };

            context.Result = new ObjectResult(new 
            { 
                error = message ?? $"You have reached the maximum number of {_limitType.ToString().ToLower()}s for your plan",
                limitType = _limitType.ToString(),
                currentCount = current,
                maxAllowed = max,
                currentPlan = features?.PlanName,
                upgradeRequired = true
            })
            {
                StatusCode = 403
            };
            return;
        }

        await next();
    }
}

public enum LimitType
{
    User,
    Branch,
    Product
}
