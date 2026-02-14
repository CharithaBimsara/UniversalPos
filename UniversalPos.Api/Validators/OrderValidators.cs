namespace UniversalPos.Api.Validators;

using FluentValidation;
using UniversalPos.Api.DTOs;

/// <summary>
/// Validator for CreateOrderRequest
/// </summary>
public class CreateOrderRequestValidator : AbstractValidator<CreateOrderRequest>
{
    private static readonly string[] ValidPaymentMethods = { "cash", "card", "transfer", "mobile", "credit", "other" };

    public CreateOrderRequestValidator()
    {
        RuleFor(x => x.BranchId)
            .NotEmpty().WithMessage("Branch is required");

        RuleFor(x => x.PaymentMethod)
            .NotEmpty().WithMessage("Payment method is required")
            .MaximumLength(50).WithMessage("Payment method cannot exceed 50 characters")
            .Must(pm => ValidPaymentMethods.Contains(pm.ToLower()))
            .WithMessage($"Payment method must be one of: {string.Join(", ", ValidPaymentMethods)}");

        RuleFor(x => x.Items)
            .NotEmpty().WithMessage("Order must have at least one item")
            .Must(items => items.Count <= 100).WithMessage("Order cannot have more than 100 items");

        RuleForEach(x => x.Items)
            .SetValidator(new CreateOrderItemRequestValidator());
    }
}

/// <summary>
/// Validator for CreateOrderItemRequest
/// </summary>
public class CreateOrderItemRequestValidator : AbstractValidator<CreateOrderItemRequest>
{
    public CreateOrderItemRequestValidator()
    {
        RuleFor(x => x.VariantId)
            .NotEmpty().WithMessage("Product variant is required");

        RuleFor(x => x.Qty)
            .GreaterThan(0).WithMessage("Quantity must be at least 1")
            .LessThanOrEqualTo(10000).WithMessage("Quantity cannot exceed 10,000 per item");

        RuleFor(x => x.Price)
            .GreaterThan(0).WithMessage("Price must be greater than 0");
    }
}

/// <summary>
/// Validator for UpdateOrderStatusRequest
/// </summary>
public class UpdateOrderStatusRequestValidator : AbstractValidator<UpdateOrderStatusRequest>
{
    private static readonly string[] ValidStatuses = { "pending", "processing", "completed", "cancelled", "refunded" };

    public UpdateOrderStatusRequestValidator()
    {
        RuleFor(x => x.Status)
            .NotEmpty().WithMessage("Status is required")
            .Must(s => ValidStatuses.Contains(s.ToLower()))
            .WithMessage($"Status must be one of: {string.Join(", ", ValidStatuses)}");
    }
}

/// <summary>
/// Validator for CreateCustomerRequest
/// </summary>
public class CreateCustomerRequestValidator : AbstractValidator<CreateCustomerRequest>
{
    public CreateCustomerRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Customer name is required")
            .MinimumLength(2).WithMessage("Customer name must be at least 2 characters")
            .MaximumLength(200).WithMessage("Customer name cannot exceed 200 characters");

        RuleFor(x => x.Mobile)
            .MaximumLength(20).WithMessage("Mobile number cannot exceed 20 characters")
            .Matches(@"^[\d\s\+\-\(\)]*$").WithMessage("Mobile number can only contain digits, spaces, and +-()")
            .When(x => !string.IsNullOrEmpty(x.Mobile));
    }
}

/// <summary>
/// Validator for UpdateCustomerRequest
/// </summary>
public class UpdateCustomerRequestValidator : AbstractValidator<UpdateCustomerRequest>
{
    public UpdateCustomerRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Customer name is required")
            .MinimumLength(2).WithMessage("Customer name must be at least 2 characters")
            .MaximumLength(200).WithMessage("Customer name cannot exceed 200 characters");

        RuleFor(x => x.Mobile)
            .MaximumLength(20).WithMessage("Mobile number cannot exceed 20 characters")
            .Matches(@"^[\d\s\+\-\(\)]*$").WithMessage("Mobile number can only contain digits, spaces, and +-()")
            .When(x => !string.IsNullOrEmpty(x.Mobile));
    }
}
