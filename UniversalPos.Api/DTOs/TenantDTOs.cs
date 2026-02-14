namespace UniversalPos.Api.DTOs;

/// <summary>
/// Response containing tenant info and admin credentials (for SuperAdmin creating tenants)
/// </summary>
public record TenantWithAdminResponse(
    Guid TenantId,
    string TenantName,
    string? PlanName,
    DateTime CreatedAt,
    // Admin credentials for sharing
    Guid AdminUserId,
    string AdminEmail,
    string AdminPassword,  // Only returned once during creation
    string AdminName);

public record CreateTenantRequest(
    string Name,
    Guid PlanId,
    string? ConnectionString = null);

// Note: UpdateTenantRequest and CreateSubscriptionPlanRequest are defined in AuthDTOs.cs

public record TenantResponse(
    Guid Id,
    string Name,
    Guid PlanId,
    string? PlanName,
    string? ConnectionString,
    DateTime CreatedAt);

public record SubscriptionPlanResponse(
    Guid Id,
    string Name,
    string FeaturesJson,
    DateTime CreatedAt);
