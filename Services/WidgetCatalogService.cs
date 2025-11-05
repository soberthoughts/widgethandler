using Microsoft.EntityFrameworkCore;
using WidgetHandler.Data;
using WidgetHandler.Models;

namespace WidgetHandler.Services;

public class WidgetCatalogService : IWidgetCatalogService
{
    private readonly IDbContextFactory<ApplicationDbContext> _contextFactory;
    private readonly ILogger<WidgetCatalogService> _logger;
    private readonly Dictionary<string, Type> _widgetTypeCache = new();

    public WidgetCatalogService(
        IDbContextFactory<ApplicationDbContext> contextFactory,
        ILogger<WidgetCatalogService> logger)
    {
        _contextFactory = contextFactory;
        _logger = logger;
    }

    public async Task RegisterWidgetAsync(string widgetKey, Type componentType, string name, string description, string? defaultParamsJson = null)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        
        var existing = await context.WidgetCatalogs
            .FirstOrDefaultAsync(w => w.WidgetKey == widgetKey);

        if (existing != null)
        {
            existing.ComponentTypeName = componentType.FullName ?? componentType.Name;
            existing.Name = name;
            existing.Description = description;
            existing.DefaultParamsJson = defaultParamsJson;
            existing.IsActive = true;
            context.WidgetCatalogs.Update(existing);
        }
        else
        {
            var widget = new WidgetCatalog
            {
                WidgetKey = widgetKey,
                ComponentTypeName = componentType.FullName ?? componentType.Name,
                Name = name,
                Description = description,
                DefaultParamsJson = defaultParamsJson,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            context.WidgetCatalogs.Add(widget);
        }

        // Cache the type
        lock (_widgetTypeCache)
        {
            _widgetTypeCache[widgetKey] = componentType;
        }

        await context.SaveChangesAsync();
        _logger.LogInformation("Widget registered: {WidgetKey} ({Type})", widgetKey, componentType.Name);
    }

    public async Task<WidgetCatalog?> GetWidgetByKeyAsync(string widgetKey)
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.WidgetCatalogs
            .FirstOrDefaultAsync(w => w.WidgetKey == widgetKey && w.IsActive);
    }

    public async Task<IEnumerable<WidgetCatalog>> GetAllWidgetsAsync()
    {
        await using var context = await _contextFactory.CreateDbContextAsync();
        return await context.WidgetCatalogs
            .Where(w => w.IsActive)
            .OrderBy(w => w.Name)
            .ToListAsync();
    }

    public Type? GetWidgetType(string widgetKey)
    {
        // Check cache first (thread-safe)
        lock (_widgetTypeCache)
        {
            if (_widgetTypeCache.TryGetValue(widgetKey, out var cachedType))
            {
                return cachedType;
            }

            // If not in cache, try to load it synchronously with lock protection
            // Use a new context instance to avoid concurrency issues
            try
            {
                using var context = _contextFactory.CreateDbContext();
                var widget = context.WidgetCatalogs
                    .AsNoTracking()
                    .FirstOrDefault(w => w.WidgetKey == widgetKey && w.IsActive);

                if (widget == null)
                {
                    _logger.LogWarning("Widget not found in catalog: {WidgetKey}", widgetKey);
                    return null;
                }

                var type = Type.GetType(widget.ComponentTypeName);
                if (type != null)
                {
                    // Double-check pattern to avoid race conditions
                    if (!_widgetTypeCache.ContainsKey(widgetKey))
                    {
                        _widgetTypeCache[widgetKey] = type;
                    }
                }
                return type;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error loading widget type: {WidgetKey}", widgetKey);
                return null;
            }
        }
    }

    public async Task InitializeCatalogAsync()
    {
        // This will be called to register all available widgets
        // Widgets will be registered in Program.cs during startup
        await Task.CompletedTask;
    }
}

