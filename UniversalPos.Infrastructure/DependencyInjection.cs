namespace UniversalPos.Infrastructure;

using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UniversalPos.Application.Interfaces;
using UniversalPos.Infrastructure.Middleware;
using UniversalPos.Infrastructure.Persistence;
using UniversalPos.Infrastructure.Services;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Register CurrentTenantService as Scoped (per-request)
        services.AddScoped<ICurrentTenantService, CurrentTenantService>();

        // Register Feature Service for subscription-based access control
        services.AddScoped<IFeatureService, FeatureService>();

        // Register Audit Service for logging changes
        services.AddScoped<IAuditService, AuditService>();

        // Register DbContext
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                configuration.GetConnectionString("DefaultConnection"),
                npgsqlOptions =>
                {
                    npgsqlOptions.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName);
                    npgsqlOptions.EnableRetryOnFailure(3);
                }));

        return services;
    }

    public static IApplicationBuilder UseInfrastructure(this IApplicationBuilder app)
    {
        // Add tenant middleware to the pipeline
        app.UseMiddleware<TenantMiddleware>();

        return app;
    }
}
