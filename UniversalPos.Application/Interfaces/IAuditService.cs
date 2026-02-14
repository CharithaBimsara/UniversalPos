namespace UniversalPos.Application.Interfaces;

/// <summary>
/// Service for audit logging - tracks who changed what and when
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// Log a create action
    /// </summary>
    Task LogCreateAsync<T>(T entity, string? description = null) where T : class;
    
    /// <summary>
    /// Log an update action with old and new values
    /// </summary>
    Task LogUpdateAsync<T>(T oldEntity, T newEntity, string? description = null) where T : class;
    
    /// <summary>
    /// Log a delete action
    /// </summary>
    Task LogDeleteAsync<T>(T entity, string? description = null) where T : class;
    
    /// <summary>
    /// Log a custom action
    /// </summary>
    Task LogActionAsync(string action, string entityType, Guid? entityId, string? description = null, object? oldValues = null, object? newValues = null);
    
    /// <summary>
    /// Log user login
    /// </summary>
    Task LogLoginAsync(Guid userId, string email, bool success, string? reason = null);
    
    /// <summary>
    /// Log user logout
    /// </summary>
    Task LogLogoutAsync(Guid userId, string email);
    
    /// <summary>
    /// Log password change
    /// </summary>
    Task LogPasswordChangeAsync(Guid userId, string email);
    
    /// <summary>
    /// Log a price change (important for business)
    /// </summary>
    Task LogPriceChangeAsync(Guid productVariantId, string productName, decimal oldPrice, decimal newPrice);
    
    /// <summary>
    /// Log a stock adjustment
    /// </summary>
    Task LogStockAdjustmentAsync(Guid stockId, string productName, int oldQuantity, int newQuantity, string reason);
}
