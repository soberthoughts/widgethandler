namespace WidgetHandler.Models;

public class Tenant
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty; // Unique tenant identifier
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    
    // Navigation properties
    public virtual ICollection<TenantPageWidget> TenantPageWidgets { get; set; } = new List<TenantPageWidget>();
    public virtual ICollection<TenantFeature> TenantFeatures { get; set; } = new List<TenantFeature>();
}

