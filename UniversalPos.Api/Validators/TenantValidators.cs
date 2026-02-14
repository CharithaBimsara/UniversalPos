namespace UniversalPos.Api.Validators;

using FluentValidation;
using UniversalPos.Api.DTOs;

// ===== Branch Validators =====

/// <summary>
/// Validator for CreateBranchRequest
/// </summary>
public class CreateBranchRequestValidator : AbstractValidator<CreateBranchRequest>
{
    public CreateBranchRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Branch name is required")
            .MinimumLength(2).WithMessage("Branch name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Branch name cannot exceed 100 characters");

        RuleFor(x => x.Location)
            .MaximumLength(255).WithMessage("Location cannot exceed 255 characters")
            .When(x => !string.IsNullOrEmpty(x.Location));
    }
}

/// <summary>
/// Validator for UpdateBranchRequest
/// </summary>
public class UpdateBranchRequestValidator : AbstractValidator<UpdateBranchRequest>
{
    public UpdateBranchRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Branch name is required")
            .MinimumLength(2).WithMessage("Branch name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Branch name cannot exceed 100 characters");

        RuleFor(x => x.Location)
            .MaximumLength(255).WithMessage("Location cannot exceed 255 characters")
            .When(x => !string.IsNullOrEmpty(x.Location));
    }
}

// ===== Tenant Validators =====

/// <summary>
/// Validator for CreateTenantRequest
/// </summary>
public class CreateTenantRequestValidator : AbstractValidator<CreateTenantRequest>
{
    public CreateTenantRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tenant name is required")
            .MinimumLength(2).WithMessage("Tenant name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Tenant name cannot exceed 100 characters");

        RuleFor(x => x.PlanId)
            .NotEmpty().WithMessage("Subscription plan is required");
    }
}

/// <summary>
/// Validator for CreateTenantWithAdminRequest
/// </summary>
public class CreateTenantWithAdminRequestValidator : AbstractValidator<CreateTenantWithAdminRequest>
{
    public CreateTenantWithAdminRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tenant name is required")
            .MinimumLength(2).WithMessage("Tenant name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Tenant name cannot exceed 100 characters");

        RuleFor(x => x.BusinessName)
            .MaximumLength(150).WithMessage("Business name cannot exceed 150 characters")
            .When(x => !string.IsNullOrEmpty(x.BusinessName));

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required")
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(255).WithMessage("Email cannot exceed 255 characters");

        RuleFor(x => x.Phone)
            .MaximumLength(20).WithMessage("Phone cannot exceed 20 characters")
            .Matches(@"^[\d\s\+\-\(\)]*$").WithMessage("Invalid phone number format")
            .When(x => !string.IsNullOrEmpty(x.Phone));

        RuleFor(x => x.Address)
            .MaximumLength(500).WithMessage("Address cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Address));

        RuleFor(x => x.PlanId)
            .NotEmpty().WithMessage("Subscription plan is required");

        RuleFor(x => x.AdminPassword)
            .NotEmpty().WithMessage("Admin password is required")
            .MinimumLength(8).WithMessage("Admin password must be at least 8 characters")
            .Matches(@"[A-Z]").WithMessage("Password must contain at least one uppercase letter")
            .Matches(@"[a-z]").WithMessage("Password must contain at least one lowercase letter")
            .Matches(@"[0-9]").WithMessage("Password must contain at least one number");

        RuleFor(x => x.AdminName)
            .NotEmpty().WithMessage("Admin name is required")
            .MinimumLength(2).WithMessage("Admin name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Admin name cannot exceed 100 characters");

        RuleFor(x => x.AdminPhone)
            .MaximumLength(20).WithMessage("Admin phone cannot exceed 20 characters")
            .When(x => !string.IsNullOrEmpty(x.AdminPhone));
    }
}

/// <summary>
/// Validator for UpdateTenantRequest
/// </summary>
public class UpdateTenantRequestValidator : AbstractValidator<UpdateTenantRequest>
{
    private static readonly string[] ValidCurrencies = { "USD", "EUR", "GBP", "CAD", "AUD", "INR", "JPY", "CNY", "BRL", "MXN", "SGD", "HKD", "KRW", "THB", "VND", "PHP", "IDR", "MYR", "ZAR", "AED", "SAR", "QAR", "KWD", "EGP", "NGN", "KES", "GHS", "TZS", "UGX" };

    public UpdateTenantRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Tenant name is required")
            .MinimumLength(2).WithMessage("Tenant name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Tenant name cannot exceed 100 characters");

        RuleFor(x => x.BusinessName)
            .MaximumLength(150).WithMessage("Business name cannot exceed 150 characters")
            .When(x => !string.IsNullOrEmpty(x.BusinessName));

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("Invalid email format")
            .MaximumLength(255).WithMessage("Email cannot exceed 255 characters")
            .When(x => !string.IsNullOrEmpty(x.Email));

        RuleFor(x => x.Phone)
            .MaximumLength(20).WithMessage("Phone cannot exceed 20 characters")
            .When(x => !string.IsNullOrEmpty(x.Phone));

        RuleFor(x => x.Address)
            .MaximumLength(500).WithMessage("Address cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Address));

        RuleFor(x => x.LogoUrl)
            .Must(BeAValidUrl).WithMessage("Logo URL must be a valid URL")
            .When(x => !string.IsNullOrEmpty(x.LogoUrl));

        RuleFor(x => x.ReceiptHeader)
            .MaximumLength(500).WithMessage("Receipt header cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.ReceiptHeader));

        RuleFor(x => x.ReceiptFooter)
            .MaximumLength(500).WithMessage("Receipt footer cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.ReceiptFooter));

        RuleFor(x => x.TaxNumber)
            .MaximumLength(50).WithMessage("Tax number cannot exceed 50 characters")
            .When(x => !string.IsNullOrEmpty(x.TaxNumber));

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required")
            .Length(3).WithMessage("Currency must be a 3-letter code")
            .Must(c => ValidCurrencies.Contains(c))
            .WithMessage("Invalid currency code");

        RuleFor(x => x.CurrencySymbol)
            .NotEmpty().WithMessage("Currency symbol is required")
            .MaximumLength(5).WithMessage("Currency symbol cannot exceed 5 characters");

        RuleFor(x => x.Timezone)
            .NotEmpty().WithMessage("Timezone is required")
            .MaximumLength(50).WithMessage("Timezone cannot exceed 50 characters");
    }

    private static bool BeAValidUrl(string? url)
    {
        if (string.IsNullOrEmpty(url)) return true;
        return Uri.TryCreate(url, UriKind.Absolute, out var uriResult) 
               && (uriResult.Scheme == Uri.UriSchemeHttp || uriResult.Scheme == Uri.UriSchemeHttps);
    }
}

/// <summary>
/// Validator for UpgradePlanRequest
/// </summary>
public class UpgradePlanRequestValidator : AbstractValidator<UpgradePlanRequest>
{
    public UpgradePlanRequestValidator()
    {
        RuleFor(x => x.NewPlanId)
            .NotEmpty().WithMessage("New plan ID is required");
    }
}

// ===== Subscription Plan Validators =====

/// <summary>
/// Validator for CreateSubscriptionPlanRequest
/// </summary>
public class CreateSubscriptionPlanRequestValidator : AbstractValidator<CreateSubscriptionPlanRequest>
{
    private static readonly string[] ValidCurrencies = { "USD", "EUR", "GBP", "CAD", "AUD", "INR", "JPY", "CNY", "BRL", "MXN" };

    public CreateSubscriptionPlanRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Plan name is required")
            .MinimumLength(2).WithMessage("Plan name must be at least 2 characters")
            .MaximumLength(50).WithMessage("Plan name cannot exceed 50 characters");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.MonthlyPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Monthly price cannot be negative")
            .LessThanOrEqualTo(10000).WithMessage("Monthly price cannot exceed 10,000");

        RuleFor(x => x.YearlyPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Yearly price cannot be negative")
            .LessThanOrEqualTo(100000).WithMessage("Yearly price cannot exceed 100,000");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required")
            .Length(3).WithMessage("Currency must be a 3-letter code")
            .Must(c => ValidCurrencies.Contains(c))
            .WithMessage("Invalid currency code");

        RuleFor(x => x.MaxUsers)
            .GreaterThan(0).WithMessage("Max users must be at least 1")
            .LessThanOrEqualTo(1000).WithMessage("Max users cannot exceed 1,000");

        RuleFor(x => x.MaxBranches)
            .GreaterThan(0).WithMessage("Max branches must be at least 1")
            .LessThanOrEqualTo(100).WithMessage("Max branches cannot exceed 100");

        RuleFor(x => x.MaxProducts)
            .GreaterThan(0).WithMessage("Max products must be at least 1")
            .LessThanOrEqualTo(1_000_000).WithMessage("Max products cannot exceed 1,000,000");

        RuleFor(x => x.MaxOrdersPerMonth)
            .GreaterThan(0).WithMessage("Max orders per month must be at least 1")
            .LessThanOrEqualTo(1_000_000).WithMessage("Max orders cannot exceed 1,000,000");

        RuleFor(x => x.TrialDays)
            .GreaterThanOrEqualTo(0).WithMessage("Trial days cannot be negative")
            .LessThanOrEqualTo(90).WithMessage("Trial days cannot exceed 90");

        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Sort order cannot be negative")
            .LessThanOrEqualTo(999).WithMessage("Sort order cannot exceed 999");

        RuleFor(x => x.FeaturesJson)
            .Must(BeValidJson).WithMessage("Features must be valid JSON")
            .When(x => !string.IsNullOrEmpty(x.FeaturesJson));
    }

    private static bool BeValidJson(string? json)
    {
        if (string.IsNullOrEmpty(json)) return true;
        try
        {
            System.Text.Json.JsonDocument.Parse(json);
            return true;
        }
        catch
        {
            return false;
        }
    }
}

/// <summary>
/// Validator for UpdateSubscriptionPlanRequest
/// </summary>
public class UpdateSubscriptionPlanRequestValidator : AbstractValidator<UpdateSubscriptionPlanRequest>
{
    private static readonly string[] ValidCurrencies = { "USD", "EUR", "GBP", "CAD", "AUD", "INR", "JPY", "CNY", "BRL", "MXN" };

    public UpdateSubscriptionPlanRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Plan name is required")
            .MinimumLength(2).WithMessage("Plan name must be at least 2 characters")
            .MaximumLength(50).WithMessage("Plan name cannot exceed 50 characters");

        RuleFor(x => x.Description)
            .MaximumLength(500).WithMessage("Description cannot exceed 500 characters")
            .When(x => !string.IsNullOrEmpty(x.Description));

        RuleFor(x => x.MonthlyPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Monthly price cannot be negative")
            .LessThanOrEqualTo(10000).WithMessage("Monthly price cannot exceed 10,000");

        RuleFor(x => x.YearlyPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Yearly price cannot be negative")
            .LessThanOrEqualTo(100000).WithMessage("Yearly price cannot exceed 100,000");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required")
            .Length(3).WithMessage("Currency must be a 3-letter code")
            .Must(c => ValidCurrencies.Contains(c))
            .WithMessage("Invalid currency code");

        RuleFor(x => x.MaxUsers)
            .GreaterThan(0).WithMessage("Max users must be at least 1")
            .LessThanOrEqualTo(1000).WithMessage("Max users cannot exceed 1,000");

        RuleFor(x => x.MaxBranches)
            .GreaterThan(0).WithMessage("Max branches must be at least 1")
            .LessThanOrEqualTo(100).WithMessage("Max branches cannot exceed 100");

        RuleFor(x => x.MaxProducts)
            .GreaterThan(0).WithMessage("Max products must be at least 1")
            .LessThanOrEqualTo(1_000_000).WithMessage("Max products cannot exceed 1,000,000");

        RuleFor(x => x.MaxOrdersPerMonth)
            .GreaterThan(0).WithMessage("Max orders per month must be at least 1")
            .LessThanOrEqualTo(1_000_000).WithMessage("Max orders cannot exceed 1,000,000");

        RuleFor(x => x.TrialDays)
            .GreaterThanOrEqualTo(0).WithMessage("Trial days cannot be negative")
            .LessThanOrEqualTo(90).WithMessage("Trial days cannot exceed 90");

        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Sort order cannot be negative")
            .LessThanOrEqualTo(999).WithMessage("Sort order cannot exceed 999");

        RuleFor(x => x.FeaturesJson)
            .Must(BeValidJson).WithMessage("Features must be valid JSON")
            .When(x => !string.IsNullOrEmpty(x.FeaturesJson));
    }

    private static bool BeValidJson(string? json)
    {
        if (string.IsNullOrEmpty(json)) return true;
        try
        {
            System.Text.Json.JsonDocument.Parse(json);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
