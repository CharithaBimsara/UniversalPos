namespace UniversalPos.Api.Validators;

using FluentValidation;
using UniversalPos.Api.DTOs;

/// <summary>
/// Validator for CreateStockRequest
/// </summary>
public class CreateStockRequestValidator : AbstractValidator<CreateStockRequest>
{
    public CreateStockRequestValidator()
    {
        RuleFor(x => x.BranchId)
            .NotEmpty().WithMessage("Branch ID is required");

        RuleFor(x => x.VariantId)
            .NotEmpty().WithMessage("Variant ID is required");

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0).WithMessage("Quantity cannot be negative")
            .LessThanOrEqualTo(1_000_000).WithMessage("Quantity cannot exceed 1,000,000");
    }
}

/// <summary>
/// Validator for UpdateStockRequest
/// </summary>
public class UpdateStockRequestValidator : AbstractValidator<UpdateStockRequest>
{
    public UpdateStockRequestValidator()
    {
        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0).WithMessage("Quantity cannot be negative")
            .LessThanOrEqualTo(1_000_000).WithMessage("Quantity cannot exceed 1,000,000");
    }
}

/// <summary>
/// Validator for AdjustStockRequest
/// </summary>
public class AdjustStockRequestValidator : AbstractValidator<AdjustStockRequest>
{
    public AdjustStockRequestValidator()
    {
        RuleFor(x => x.AdjustmentQuantity)
            .NotEqual(0).WithMessage("Adjustment quantity cannot be zero")
            .InclusiveBetween(-100_000, 100_000)
            .WithMessage("Adjustment quantity must be between -100,000 and 100,000");
    }
}

/// <summary>
/// Validator for BulkInitializeStockRequest
/// </summary>
public class BulkInitializeStockRequestValidator : AbstractValidator<BulkInitializeStockRequest>
{
    public BulkInitializeStockRequestValidator()
    {
        RuleFor(x => x.BranchId)
            .NotEmpty().WithMessage("Branch ID is required");

        RuleFor(x => x.Items)
            .NotNull().WithMessage("Items list is required")
            .NotEmpty().WithMessage("At least one item is required")
            .Must(items => items.Count <= 500)
            .WithMessage("Cannot initialize more than 500 items at once");

        RuleForEach(x => x.Items)
            .SetValidator(new BulkStockItemValidator());
    }
}

/// <summary>
/// Validator for BulkStockItem
/// </summary>
public class BulkStockItemValidator : AbstractValidator<BulkStockItem>
{
    public BulkStockItemValidator()
    {
        RuleFor(x => x.VariantId)
            .NotEmpty().WithMessage("Variant ID is required");

        RuleFor(x => x.Quantity)
            .GreaterThanOrEqualTo(0).WithMessage("Quantity cannot be negative")
            .LessThanOrEqualTo(1_000_000).WithMessage("Quantity cannot exceed 1,000,000");
    }
}
