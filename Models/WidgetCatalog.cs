namespace WidgetHandler.Models;

public class WidgetCatalog
{
    public int Id { get; set; }
    public string WidgetKey { get; set; } = string.Empty; // Unique key, e.g., "ChartWidget", "TableWidget"
    public string ComponentTypeName { get; set; } = string.Empty; // Full type name for DynamicComponent
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? DefaultParamsJson { get; set; } // Default JSON parameters
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    public virtual ICollection<TenantPageWidget> TenantPageWidgets { get; set; } = new List<TenantPageWidget>();
}

