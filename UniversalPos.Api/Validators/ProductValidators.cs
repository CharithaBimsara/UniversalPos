namespace UniversalPos.Api.Validators;

using FluentValidation;
using UniversalPos.Api.DTOs;

/// <summary>
/// Validator for CreateProductRequest
/// </summary>
public class CreateProductRequestValidator : AbstractValidator<CreateProductRequest>
{
    public CreateProductRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required")
            .MinimumLength(2).WithMessage("Product name must be at least 2 characters")
            .MaximumLength(200).WithMessage("Product name cannot exceed 200 characters");

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Category is required");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters")
            .When(x => x.Description != null);

        RuleFor(x => x.Variants)
            .Must(v => v == null || v.Count <= 50)
            .WithMessage("Cannot add more than 50 variants at once");

        RuleForEach(x => x.Variants)
            .SetValidator(new CreateProductVariantRequestValidator())
            .When(x => x.Variants != null && x.Variants.Any());
    }
}

/// <summary>
/// Validator for UpdateProductRequest
/// </summary>
public class UpdateProductRequestValidator : AbstractValidator<UpdateProductRequest>
{
    public UpdateProductRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Product name is required")
            .MinimumLength(2).WithMessage("Product name must be at least 2 characters")
            .MaximumLength(200).WithMessage("Product name cannot exceed 200 characters");

        RuleFor(x => x.CategoryId)
            .NotEmpty().WithMessage("Category is required");

        RuleFor(x => x.Description)
            .MaximumLength(1000).WithMessage("Description cannot exceed 1000 characters")
            .When(x => x.Description != null);
    }
}

/// <summary>
/// Validator for CreateProductVariantRequest
/// </summary>
public class CreateProductVariantRequestValidator : AbstractValidator<CreateProductVariantRequest>
{
    public CreateProductVariantRequestValidator()
    {
        RuleFor(x => x.VariantName)
            .NotEmpty().WithMessage("Variant name is required")
            .MinimumLength(1).WithMessage("Variant name must be at least 1 character")
            .MaximumLength(100).WithMessage("Variant name cannot exceed 100 characters");

        RuleFor(x => x.Barcode)
            .MaximumLength(50).WithMessage("Barcode cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z0-9-]*$").WithMessage("Barcode can only contain letters, numbers and hyphens")
            .When(x => !string.IsNullOrEmpty(x.Barcode));

        RuleFor(x => x.SKU)
            .MaximumLength(50).WithMessage("SKU cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z0-9-_]*$").WithMessage("SKU can only contain letters, numbers, hyphens and underscores")
            .When(x => !string.IsNullOrEmpty(x.SKU));

        RuleFor(x => x.CostPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Cost price must be 0 or greater");

        RuleFor(x => x.SellingPrice)
            .GreaterThan(0).WithMessage("Selling price must be greater than 0")
            .GreaterThanOrEqualTo(x => x.CostPrice)
            .WithMessage("Selling price should be greater than or equal to cost price (you're selling at a loss!)");
    }
}

/// <summary>
/// Validator for UpdateProductVariantRequest
/// </summary>
public class UpdateProductVariantRequestValidator : AbstractValidator<UpdateProductVariantRequest>
{
    public UpdateProductVariantRequestValidator()
    {
        RuleFor(x => x.VariantName)
            .NotEmpty().WithMessage("Variant name is required")
            .MinimumLength(1).WithMessage("Variant name must be at least 1 character")
            .MaximumLength(100).WithMessage("Variant name cannot exceed 100 characters");

        RuleFor(x => x.Barcode)
            .MaximumLength(50).WithMessage("Barcode cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z0-9-]*$").WithMessage("Barcode can only contain letters, numbers and hyphens")
            .When(x => !string.IsNullOrEmpty(x.Barcode));

        RuleFor(x => x.SKU)
            .MaximumLength(50).WithMessage("SKU cannot exceed 50 characters")
            .Matches(@"^[a-zA-Z0-9-_]*$").WithMessage("SKU can only contain letters, numbers, hyphens and underscores")
            .When(x => !string.IsNullOrEmpty(x.SKU));

        RuleFor(x => x.CostPrice)
            .GreaterThanOrEqualTo(0).WithMessage("Cost price must be 0 or greater");

        RuleFor(x => x.SellingPrice)
            .GreaterThan(0).WithMessage("Selling price must be greater than 0");
    }
}

/// <summary>
/// Validator for CreateCategoryRequest
/// </summary>
public class CreateCategoryRequestValidator : AbstractValidator<CreateCategoryRequest>
{
    public CreateCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required")
            .MinimumLength(2).WithMessage("Category name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Category name cannot exceed 100 characters");
    }
}

/// <summary>
/// Validator for UpdateCategoryRequest
/// </summary>
public class UpdateCategoryRequestValidator : AbstractValidator<UpdateCategoryRequest>
{
    public UpdateCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Category name is required")
            .MinimumLength(2).WithMessage("Category name must be at least 2 characters")
            .MaximumLength(100).WithMessage("Category name cannot exceed 100 characters");
    }
}
