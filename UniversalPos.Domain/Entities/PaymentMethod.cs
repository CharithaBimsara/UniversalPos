namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

/// <summary>
/// Represents a payment method configuration
/// </summary>
public class PaymentMethod : BaseEntity
{
    public required string Name { get; set; }
    public PaymentMethodType Type { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public bool RequiresReference { get; set; } = false; // Requires transaction reference
    public decimal? MinAmount { get; set; }
    public decimal? MaxAmount { get; set; }
    public decimal ProcessingFeePercent { get; set; } = 0;
    public decimal ProcessingFeeFixed { get; set; } = 0;
    public int SortOrder { get; set; } = 0;
    
    // For integration settings
    public string? ProviderName { get; set; }
    public string? ApiKey { get; set; }
    public string? ApiSecret { get; set; }
    
    // Navigation
    public Guid TenantId { get; set; }
    public virtual Tenant? Tenant { get; set; }
}

public enum PaymentMethodType
{
    Cash,
    Card,
    MobileMoney,
    BankTransfer,
    Cheque,
    Credit,
    GiftCard,
    StoreCredit,
    Other
}
