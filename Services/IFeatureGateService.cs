namespace WidgetHandler.Services;

public interface IFeatureGateService
{
    /// <summary>
    /// Checks if a feature is enabled for a specific tenant
    /// </summary>
    Task<bool> IsFeatureEnabledAsync(int tenantId, string featureKey);
    
    /// <summary>
    /// Gets feature configuration as JSON string
    /// </summary>
    Task<string?> GetFeatureConfigurationAsync(int tenantId, string featureKey);
    
    /// <summary>
    /// Gets feature configuration as typed object
    /// </summary>
    Task<T?> GetFeatureConfigurationAsync<T>(int tenantId, string featureKey) where T : class;
    
    /// <summary>
    /// Enables or disables a feature for a tenant
    /// </summary>
    Task SetFeatureEnabledAsync(int tenantId, string featureKey, bool enabled, string? configurationJson = null);
    
    /// <summary>
    /// Invalidates cache for a specific tenant
    /// </summary>
    void InvalidateTenantCache(int tenantId);
}

