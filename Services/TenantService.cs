using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using WidgetHandler.Data;
using WidgetHandler.Models;

namespace WidgetHandler.Services;

public class TenantService : ITenantService
{
    private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;
    private readonly IMemoryCache _cache;
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ILogger<TenantService> _logger;
    private const string CacheKeyPrefix = "tenant_pagewidgets_";

    public TenantService(
        IDbContextFactory<ApplicationDbContext> contextFactory,
        IMemoryCache cache,
        IHttpContextAccessor httpContextAccessor,
        ILogger<TenantService> logger)
    {
        _contextFactory = contextFactory;
        _cache = cache;
        _httpContextAccessor = httpContextAccessor;
        _logger = logger;
    }

    public async Task<Tenant?> GetTenantAsync(int tenantId)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == tenantId && t.IsActive);
    }

    public async Task<Tenant?> GetTenantByCodeAsync(string tenantCode)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.Tenants
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Code == tenantCode && t.IsActive);
    }

    public async Task<Tenant?> GetCurrentTenantAsync()
    {
        // In a real implementation, you might extract tenant from:
        // - HTTP Header (X-Tenant-Code)
        // - Subdomain (tenant1.yourapp.com)
        // - Route parameter
        // - Claim in authentication token
        
        var httpContext = _httpContextAccessor.HttpContext;
        if (httpContext == null)
        {
            return null;
        }

        // Try to get from header first
        if (httpContext.Request.Headers.TryGetValue("X-Tenant-Code", out var tenantCodeHeader))
        {
            var tenantCode = tenantCodeHeader.ToString();
            if (!string.IsNullOrEmpty(tenantCode))
            {
                return await GetTenantByCodeAsync(tenantCode);
            }
        }

        // Try to get from query string
        if (httpContext.Request.Query.TryGetValue("tenant", out var tenantQuery))
        {
            var tenantCode = tenantQuery.ToString();
            if (!string.IsNullOrEmpty(tenantCode))
            {
                return await GetTenantByCodeAsync(tenantCode);
            }
        }

        // Default tenant for demo purposes
        // In production, you might want to return null or throw if tenant is required
        return await GetTenantByCodeAsync("default");
    }

    public async Task<IEnumerable<TenantPageWidget>> GetPageWidgetsAsync(int tenantId, string pageRoute)
    {
        var cacheKey = $"{CacheKeyPrefix}{tenantId}_{pageRoute}";
        
        if (_cache.TryGetValue(cacheKey, out IEnumerable<TenantPageWidget>? cachedWidgets))
        {
            return cachedWidgets ?? Enumerable.Empty<TenantPageWidget>();
        }

        // Use IDbContextFactory to create a new context for this operation
        // This avoids concurrency issues in Blazor Server
        await using var context = await _contextFactory.CreateDbContextAsync();
        
        // Use AsNoTracking() for read-only operations to avoid tracking issues
        var widgets = await context.TenantPageWidgets
            .AsNoTracking()
            .Include(tpw => tpw.WidgetCatalog)
            .Include(tpw => tpw.Page)
            .Where(tpw => tpw.TenantId == tenantId 
                       && tpw.Page.Route == pageRoute 
                       && tpw.IsVisible
                       && tpw.WidgetCatalog.IsActive)
            .OrderBy(tpw => tpw.DisplayOrder)
            .ToListAsync();

        _cache.Set(cacheKey, widgets, TimeSpan.FromMinutes(10));
        
        _logger.LogInformation("Loaded {Count} widgets for Tenant={TenantId}, Page={PageRoute}", 
            widgets.Count, tenantId, pageRoute);

        return widgets;
    }
}

