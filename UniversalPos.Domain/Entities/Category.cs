namespace UniversalPos.Domain.Entities;

using UniversalPos.Domain.Common;

public class Category : TenantEntity
{
    public string Name { get; set; } = string.Empty;
    
    // Navigation properties
    public ICollection<Product> Products { get; set; } = new List<Product>();
}
