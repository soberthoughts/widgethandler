namespace WidgetHandler.Models;

public class TenantFeature
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string FeatureKey { get; set; } = string.Empty; // e.g., "ExportData", "AdvancedReports"
    public bool IsEnabled { get; set; } = true;
    public string? ConfigurationJson { get; set; } // Additional configuration for the feature
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    
    // Navigation properties
    public virtual Tenant Tenant { get; set; } = null!;
}

