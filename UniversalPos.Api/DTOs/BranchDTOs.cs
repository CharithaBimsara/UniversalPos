namespace UniversalPos.Api.DTOs;

public record CreateBranchRequest(
    string Name,
    string? Location);

public record UpdateBranchRequest(
    string Name,
    string? Location);

public record BranchResponse(
    Guid Id,
    Guid TenantId,
    string Name,
    string? Location,
    DateTime CreatedAt);
