using WidgetHandler.Models;

namespace WidgetHandler.Services;

public interface ITenantService
{
    /// <summary>
    /// Gets tenant by ID
    /// </summary>
    Task<Tenant?> GetTenantAsync(int tenantId);
    
    /// <summary>
    /// Gets tenant by code
    /// </summary>
    Task<Tenant?> GetTenantByCodeAsync(string tenantCode);
    
    /// <summary>
    /// Gets current tenant from request context (e.g., from header, subdomain, etc.)
    /// </summary>
    Task<Tenant?> GetCurrentTenantAsync();
    
    /// <summary>
    /// Gets all widgets for a tenant page
    /// </summary>
    Task<IEnumerable<TenantPageWidget>> GetPageWidgetsAsync(int tenantId, string pageRoute);
}

