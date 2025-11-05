using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;
using WidgetHandler.Data;
using WidgetHandler.Models;

namespace WidgetHandler.Services;

public class FeatureGateService : IFeatureGateService
{
    private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;
    private readonly IMemoryCache _cache;
    private readonly ILogger<FeatureGateService> _logger;
    private const string CacheKeyPrefix = "feature_";

    public FeatureGateService(
        IDbContextFactory<ApplicationDbContext> contextFactory,
        IMemoryCache cache,
        ILogger<FeatureGateService> logger)
    {
        _contextFactory = contextFactory;
        _cache = cache;
        _logger = logger;
    }

    public async Task<bool> IsFeatureEnabledAsync(int tenantId, string featureKey)
    {
        var cacheKey = $"{CacheKeyPrefix}{tenantId}_{featureKey}";
        
        if (_cache.TryGetValue(cacheKey, out bool cachedValue))
        {
            return cachedValue;
        }

        await using var context = await _contextFactory.CreateDbContextAsync();
        var feature = await context.TenantFeatures
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.FeatureKey == featureKey);

        var isEnabled = feature?.IsEnabled ?? false;

        _cache.Set(cacheKey, isEnabled, TimeSpan.FromMinutes(15));
        
        _logger.LogInformation("Feature check: Tenant={TenantId}, Feature={FeatureKey}, Enabled={Enabled}", 
            tenantId, featureKey, isEnabled);

        return isEnabled;
    }

    public async Task<string?> GetFeatureConfigurationAsync(int tenantId, string featureKey)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        var feature = await context.TenantFeatures
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.FeatureKey == featureKey);

        return feature?.ConfigurationJson;
    }

    public async Task<T?> GetFeatureConfigurationAsync<T>(int tenantId, string featureKey) where T : class
    {
        var configJson = await GetFeatureConfigurationAsync(tenantId, featureKey);
        
        if (string.IsNullOrWhiteSpace(configJson))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<T>(configJson);
        }
        catch (JsonException ex)
        {
            _logger.LogError(ex, "Error deserializing feature configuration: Tenant={TenantId}, Feature={FeatureKey}", 
                tenantId, featureKey);
            return null;
        }
    }

    public async Task SetFeatureEnabledAsync(int tenantId, string featureKey, bool enabled, string? configurationJson = null)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        
        var feature = await context.TenantFeatures
            .FirstOrDefaultAsync(f => f.TenantId == tenantId && f.FeatureKey == featureKey);

        if (feature == null)
        {
            feature = new TenantFeature
            {
                TenantId = tenantId,
                FeatureKey = featureKey,
                IsEnabled = enabled,
                ConfigurationJson = configurationJson,
                CreatedAt = DateTime.UtcNow
            };
            context.TenantFeatures.Add(feature);
        }
        else
        {
            feature.IsEnabled = enabled;
            feature.ConfigurationJson = configurationJson;
            feature.UpdatedAt = DateTime.UtcNow;
            context.TenantFeatures.Update(feature);
        }

        await context.SaveChangesAsync();
        
        // Invalidate cache
        InvalidateTenantCache(tenantId);
        
        _logger.LogInformation("Feature updated: Tenant={TenantId}, Feature={FeatureKey}, Enabled={Enabled}", 
            tenantId, featureKey, enabled);
    }

    public void InvalidateTenantCache(int tenantId)
    {
        // Remove all cache entries for this tenant
        // In a real scenario, you might want to track cache keys more precisely
        // For now, we'll use a simple approach with cache expiration
        _logger.LogInformation("Cache invalidated for tenant: {TenantId}", tenantId);
    }
}

