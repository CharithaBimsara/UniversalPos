namespace UniversalPos.Infrastructure.Middleware;

using Microsoft.AspNetCore.Http;
using System.Security.Claims;
using UniversalPos.Application.Interfaces;

/// <summary>
/// Middleware to extract TenantId from JWT claims (secure) or header (SuperAdmin fallback)
/// SECURITY: Regular users CANNOT override their TenantId via header - it comes from JWT
/// </summary>
public class TenantMiddleware
{
    private readonly RequestDelegate _next;
    private const string TenantIdHeader = "X-Tenant-Id";
    private const string TenantIdClaimType = "tenant_id";

    public TenantMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context, ICurrentTenantService currentTenantService)
    {
        Guid? tenantId = null;
        
        // 1. FIRST: Try to get TenantId from JWT claims (most secure, cannot be spoofed)
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var tenantClaim = context.User.FindFirst(TenantIdClaimType)?.Value;
            if (!string.IsNullOrEmpty(tenantClaim) && Guid.TryParse(tenantClaim, out var jwtTenantId))
            {
                tenantId = jwtTenantId;
            }
            
            // 2. ONLY SuperAdmin can override tenant via header (for managing other tenants)
            var roleClaim = context.User.FindFirst(ClaimTypes.Role)?.Value 
                         ?? context.User.FindFirst("role")?.Value;
            
            if (roleClaim == "SuperAdmin" && context.Request.Headers.TryGetValue(TenantIdHeader, out var headerValue))
            {
                if (Guid.TryParse(headerValue, out var headerTenantId))
                {
                    tenantId = headerTenantId;
                }
            }
        }
        else
        {
            // 3. For unauthenticated requests (public endpoints), allow header-based tenant
            if (context.Request.Headers.TryGetValue(TenantIdHeader, out var headerValue))
            {
                if (Guid.TryParse(headerValue, out var headerTenantId))
                {
                    tenantId = headerTenantId;
                }
            }
        }

        if (tenantId.HasValue)
        {
            currentTenantService.SetTenant(tenantId.Value);
        }

        await _next(context);
    }
}
