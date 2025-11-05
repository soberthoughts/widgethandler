using WidgetHandler.Models;

namespace WidgetHandler.Services;

public interface IWidgetCatalogService
{
    /// <summary>
    /// Registers a widget component in the catalog
    /// </summary>
    Task RegisterWidgetAsync(string widgetKey, Type componentType, string name, string description, string? defaultParamsJson = null);
    
    /// <summary>
    /// Gets a widget catalog entry by key
    /// </summary>
    Task<WidgetCatalog?> GetWidgetByKeyAsync(string widgetKey);
    
    /// <summary>
    /// Gets all active widgets from the catalog
    /// </summary>
    Task<IEnumerable<WidgetCatalog>> GetAllWidgetsAsync();
    
    /// <summary>
    /// Gets the Type for a widget key (for DynamicComponent)
    /// </summary>
    Type? GetWidgetType(string widgetKey);
    
    /// <summary>
    /// Initializes the catalog with default widgets
    /// </summary>
    Task InitializeCatalogAsync();
}

