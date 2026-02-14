namespace UniversalPos.Infrastructure.Services;

using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using UniversalPos.Application.Interfaces;
using UniversalPos.Domain.Common;
using UniversalPos.Domain.Entities;
using UniversalPos.Infrastructure.Persistence;

/// <summary>
/// Service for audit logging - tracks who changed what and when
/// </summary>
public class AuditService : IAuditService
{
    private readonly ApplicationDbContext _context;
    private readonly ICurrentTenantService _tenantService;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly JsonSerializerOptions _jsonOptions;

    public AuditService(
        ApplicationDbContext context,
        ICurrentTenantService tenantService,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _tenantService = tenantService;
        _httpContextAccessor = httpContextAccessor;
        _jsonOptions = new JsonSerializerOptions
        {
            WriteIndented = false,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    private Guid? GetCurrentUserId()
    {
        var userIdClaim = _httpContextAccessor.HttpContext?.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : null;
    }

    private string? GetIpAddress()
    {
        var context = _httpContextAccessor.HttpContext;
        if (context == null) return null;
        
        // Check for forwarded IP (when behind proxy/load balancer)
        var forwardedFor = context.Request.Headers["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            return forwardedFor.Split(',').First().Trim();
        }
        
        return context.Connection.RemoteIpAddress?.ToString();
    }

    private string? GetUserAgent()
    {
        return _httpContextAccessor.HttpContext?.Request.Headers["User-Agent"].FirstOrDefault();
    }

    private Guid? GetEntityId<T>(T entity) where T : class
    {
        if (entity is BaseEntity baseEntity)
            return baseEntity.Id;
        return null;
    }

    private string SerializeEntity<T>(T entity) where T : class
    {
        try
        {
            // Only serialize relevant properties, exclude navigation properties
            var type = entity.GetType();
            var properties = type.GetProperties()
                .Where(p => !p.PropertyType.IsClass || p.PropertyType == typeof(string))
                .ToDictionary(p => p.Name, p => p.GetValue(entity));
            
            return JsonSerializer.Serialize(properties, _jsonOptions);
        }
        catch
        {
            return "{}";
        }
    }

    public async Task LogCreateAsync<T>(T entity, string? description = null) where T : class
    {
        var entityType = typeof(T).Name;
        var entityId = GetEntityId(entity);

        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = "CREATE",
            EntityType = entityType,
            EntityId = entityId,
            OldValues = null,
            NewValues = SerializeEntity(entity),
            Description = description ?? $"Created {entityType}",
            TenantId = _tenantService.TenantId,
            UserId = GetCurrentUserId(),
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task LogUpdateAsync<T>(T oldEntity, T newEntity, string? description = null) where T : class
    {
        var entityType = typeof(T).Name;
        var entityId = GetEntityId(newEntity);

        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = "UPDATE",
            EntityType = entityType,
            EntityId = entityId,
            OldValues = SerializeEntity(oldEntity),
            NewValues = SerializeEntity(newEntity),
            Description = description ?? $"Updated {entityType}",
            TenantId = _tenantService.TenantId,
            UserId = GetCurrentUserId(),
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task LogDeleteAsync<T>(T entity, string? description = null) where T : class
    {
        var entityType = typeof(T).Name;
        var entityId = GetEntityId(entity);

        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = "DELETE",
            EntityType = entityType,
            EntityId = entityId,
            OldValues = SerializeEntity(entity),
            NewValues = null,
            Description = description ?? $"Deleted {entityType}",
            TenantId = _tenantService.TenantId,
            UserId = GetCurrentUserId(),
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task LogActionAsync(
        string action, 
        string entityType, 
        Guid? entityId, 
        string? description = null, 
        object? oldValues = null, 
        object? newValues = null)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = action.ToUpperInvariant(),
            EntityType = entityType,
            EntityId = entityId,
            OldValues = oldValues != null ? JsonSerializer.Serialize(oldValues, _jsonOptions) : null,
            NewValues = newValues != null ? JsonSerializer.Serialize(newValues, _jsonOptions) : null,
            Description = description,
            TenantId = _tenantService.TenantId,
            UserId = GetCurrentUserId(),
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task LogLoginAsync(Guid userId, string email, bool success, string? reason = null)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = success ? "LOGIN_SUCCESS" : "LOGIN_FAILED",
            EntityType = "User",
            EntityId = userId,
            OldValues = null,
            NewValues = JsonSerializer.Serialize(new { email, success, reason }, _jsonOptions),
            Description = success ? $"User {email} logged in" : $"Failed login attempt for {email}: {reason}",
            TenantId = _tenantService.TenantId,
            UserId = success ? userId : null,
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task LogLogoutAsync(Guid userId, string email)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = "LOGOUT",
            EntityType = "User",
            EntityId = userId,
            OldValues = null,
            NewValues = JsonSerializer.Serialize(new { email }, _jsonOptions),
            Description = $"User {email} logged out",
            TenantId = _tenantService.TenantId,
            UserId = userId,
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task LogPasswordChangeAsync(Guid userId, string email)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = "PASSWORD_CHANGE",
            EntityType = "User",
            EntityId = userId,
            OldValues = null,
            NewValues = null, // Don't log password data
            Description = $"Password changed for {email}",
            TenantId = _tenantService.TenantId,
            UserId = userId,
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task LogPriceChangeAsync(Guid productVariantId, string productName, decimal oldPrice, decimal newPrice)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = "PRICE_CHANGE",
            EntityType = "ProductVariant",
            EntityId = productVariantId,
            OldValues = JsonSerializer.Serialize(new { price = oldPrice }, _jsonOptions),
            NewValues = JsonSerializer.Serialize(new { price = newPrice }, _jsonOptions),
            Description = $"Price changed for {productName}: {oldPrice:C} → {newPrice:C}",
            TenantId = _tenantService.TenantId,
            UserId = GetCurrentUserId(),
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }

    public async Task LogStockAdjustmentAsync(Guid stockId, string productName, int oldQuantity, int newQuantity, string reason)
    {
        var log = new AuditLog
        {
            Id = Guid.NewGuid(),
            Action = "STOCK_ADJUSTMENT",
            EntityType = "Stock",
            EntityId = stockId,
            OldValues = JsonSerializer.Serialize(new { quantity = oldQuantity }, _jsonOptions),
            NewValues = JsonSerializer.Serialize(new { quantity = newQuantity, reason }, _jsonOptions),
            Description = $"Stock adjusted for {productName}: {oldQuantity} → {newQuantity} ({(newQuantity > oldQuantity ? "+" : "")}{newQuantity - oldQuantity}). Reason: {reason}",
            TenantId = _tenantService.TenantId,
            UserId = GetCurrentUserId(),
            IpAddress = GetIpAddress(),
            UserAgent = GetUserAgent(),
            CreatedAt = DateTime.UtcNow
        };

        _context.AuditLogs.Add(log);
        await _context.SaveChangesAsync();
    }
}
