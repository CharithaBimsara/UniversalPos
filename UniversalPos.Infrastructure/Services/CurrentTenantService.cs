namespace UniversalPos.Infrastructure.Services;

using UniversalPos.Application.Interfaces;

public class CurrentTenantService : ICurrentTenantService
{
    public Guid? TenantId { get; private set; }

    public void SetTenant(Guid tenantId)
    {
        TenantId = tenantId;
    }
}
