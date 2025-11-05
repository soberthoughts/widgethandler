namespace WidgetHandler.Models;

public class TenantPageWidget
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public int PageId { get; set; }
    public int WidgetCatalogId { get; set; }
    public int DisplayOrder { get; set; } // Order in which widgets appear on the page
    public string? ParamsJson { get; set; } // JSON parameters specific to this tenant/page/widget instance
    public bool IsVisible { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    
    // Navigation properties
    public virtual Tenant Tenant { get; set; } = null!;
    public virtual Page Page { get; set; } = null!;
    public virtual WidgetCatalog WidgetCatalog { get; set; } = null!;
}

