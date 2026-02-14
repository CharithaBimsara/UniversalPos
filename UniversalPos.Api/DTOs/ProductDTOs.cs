namespace UniversalPos.Api.DTOs;

public record CreateProductRequest(
    string Name,
    string? Description,
    Guid CategoryId,
    List<CreateProductVariantRequest>? Variants = null);

public record UpdateProductRequest(
    string Name,
    string? Description,
    Guid CategoryId);

public record CreateProductVariantRequest(
    string VariantName,
    string? Barcode,
    string? SKU,
    decimal CostPrice,
    decimal SellingPrice);

public record UpdateProductVariantRequest(
    string VariantName,
    string? Barcode,
    string? SKU,
    decimal CostPrice,
    decimal SellingPrice);

public record ProductResponse(
    Guid Id,
    Guid TenantId,
    string Name,
    string? Description,
    Guid CategoryId,
    string? CategoryName,
    DateTime CreatedAt,
    List<ProductVariantResponse> Variants);

public record ProductVariantResponse(
    Guid Id,
    Guid ProductId,
    string VariantName,
    string? Barcode,
    string? SKU,
    decimal CostPrice,
    decimal SellingPrice,
    DateTime CreatedAt);

public record CreateCategoryRequest(string Name);

public record UpdateCategoryRequest(string Name);

public record CategoryResponse(
    Guid Id,
    Guid TenantId,
    string Name,
    DateTime CreatedAt);
