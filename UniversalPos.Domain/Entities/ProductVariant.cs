namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class ProductVariant : TenantEntity
{
    public Guid ProductId { get; set; }
    public string VariantName { get; set; } = string.Empty;
    public string? Barcode { get; set; }
    public string? SKU { get; set; }
    public decimal CostPrice { get; set; }
    public decimal SellingPrice { get; set; }
    
    // Navigation properties
    public Product Product { get; set; } = null!;
    public ICollection<Stock> Stocks { get; set; } = new List<Stock>();
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
