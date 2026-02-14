namespace UniversalPos.Api.DTOs;

public record CreateOrderRequest(
    Guid BranchId,
    Guid? CustomerId,
    string PaymentMethod,
    List<CreateOrderItemRequest> Items);

public record CreateOrderItemRequest(
    Guid VariantId,
    int Qty,
    decimal Price);

public record UpdateOrderStatusRequest(
    string Status);

public record OrderResponse(
    Guid Id,
    Guid TenantId,
    Guid BranchId,
    string? BranchName,
    Guid? CustomerId,
    string? CustomerName,
    string OrderNumber,
    decimal TotalAmount,
    string PaymentMethod,
    string Status,
    DateTime CreatedAt,
    List<OrderItemResponse> Items);

public record OrderItemResponse(
    Guid Id,
    Guid VariantId,
    string? VariantName,
    string? ProductName,
    int Qty,
    decimal Price,
    decimal Total);

public record CustomerResponse(
    Guid Id,
    Guid TenantId,
    string Name,
    string? Mobile,
    DateTime CreatedAt);

public record CreateCustomerRequest(
    string Name,
    string? Mobile);

public record UpdateCustomerRequest(
    string Name,
    string? Mobile);
