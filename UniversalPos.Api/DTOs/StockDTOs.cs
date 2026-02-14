namespace UniversalPos.Api.DTOs;

public record CreateStockRequest(
    Guid BranchId,
    Guid VariantId,
    int Quantity);

public record UpdateStockRequest(
    int Quantity);

public record AdjustStockRequest(
    int AdjustmentQuantity);

public record StockResponse(
    Guid Id,
    Guid TenantId,
    Guid BranchId,
    string? BranchName,
    Guid VariantId,
    string? VariantName,
    string? ProductName,
    int Quantity,
    DateTime CreatedAt);

/// <summary>
/// Variant that doesn't have stock in a specific branch
/// </summary>
public record UnstockedVariantResponse(
    Guid VariantId,
    Guid ProductId,
    string ProductName,
    string VariantName,
    string? CategoryName,
    string? Barcode,
    string? SKU,
    decimal SellingPrice);

/// <summary>
/// Request to initialize stock for multiple variants at once
/// </summary>
public record BulkInitializeStockRequest(
    Guid BranchId,
    List<BulkStockItem> Items);

public record BulkStockItem(
    Guid VariantId,
    int Quantity);
