# WidgetHandler - Multi-Tenant Dynamic Widget System

This project implements a complete multi-tenant architecture for managing Razor pages and components dynamically without requiring rebuilds or redeployments.

## Architecture Overview

The solution allows each tenant (customer) to have a personalized set of widgets, pages, and features configured through a database, enabling runtime configuration changes without code modifications.

### Key Components

1. **Widget Catalog** - Registry of all available Blazor components
2. **Database Models** - Tenant, Page, WidgetCatalog, TenantPageWidget, TenantFeature
3. **Dynamic Widget Renderer** - Component that loads and renders widgets based on database configuration
4. **Feature Gate Service** - Controls feature access per tenant
5. **Admin Panel** - Web interface for managing widgets and features
6. **Caching Layer** - Performance optimization with cache invalidation

## Features

- ✅ **Multi-Tenant Support** - Each tenant can have different widget configurations
- ✅ **Dynamic Component Loading** - Widgets loaded at runtime using `DynamicComponent`
- ✅ **Feature Gates** - Control feature access per tenant (both UI and API)
- ✅ **Admin Interface** - Manage widgets and features without code changes
- ✅ **Caching** - Memory cache with invalidation support
- ✅ **Security** - Whitelist-based widget registration (only registered widgets can be loaded)

## Project Structure

```
WidgetHandler/
├── Components/
│   ├── Pages/
│   │   ├── Admin/
│   │   │   ├── WidgetManagement.razor    # Admin panel for widget configuration
│   │   │   └── FeatureManagement.razor   # Admin panel for feature management
│   │   ├── Dashboard.razor               # Example dashboard page
│   │   └── DynamicPage.razor             # Generic dynamic page renderer
│   └── Widgets/
│       ├── DynamicWidgetRenderer.razor   # Core dynamic widget renderer
│       ├── ChartWidget.razor             # Sample chart widget
│       ├── TableWidget.razor             # Sample table widget
│       ├── PanelWidget.razor             # Sample panel widget
│       └── StatCardWidget.razor          # Sample stat card widget
├── Controllers/
│   └── ApiController.cs                  # Example API with feature gates
├── Data/
│   ├── ApplicationDbContext.cs           # EF Core DbContext
│   └── DatabaseSeeder.cs                 # Database seeding
├── Models/
│   ├── Tenant.cs
│   ├── Page.cs
│   ├── WidgetCatalog.cs
│   ├── TenantPageWidget.cs
│   └── TenantFeature.cs
├── Services/
│   ├── IWidgetCatalogService.cs
│   ├── WidgetCatalogService.cs
│   ├── IFeatureGateService.cs
│   ├── FeatureGateService.cs
│   ├── ITenantService.cs
│   └── TenantService.cs
└── Attributes/
    └── FeatureGateAttribute.cs           # Attribute for API feature control
```

## Getting Started

### Prerequisites

- .NET 8.0 SDK
- SQLite (included, or configure SQL Server in `Program.cs`)

### Installation

1. **Restore NuGet packages:**
   ```bash
   dotnet restore
   ```

2. **Run the application:**
   ```bash
   dotnet run
   ```

3. **Access the application:**
   - Home: `https://localhost:5001` (or the port shown in console)
   - Dashboard: `https://localhost:5001/dashboard`
   - Admin - Widget Management: `https://localhost:5001/admin/widgets`
   - Admin - Feature Management: `https://localhost:5001/admin/features`

### Database

The application uses SQLite by default (file: `widgethandler.db`). The database is automatically created and seeded on first run.

To use SQL Server instead, update `Program.cs`:

```csharp
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
```

And add the connection string to `appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=WidgetHandler;Trusted_Connection=True;"
  }
}
```

## Usage

### 1. Using Dynamic Widget Renderer

In any Razor page, use the `DynamicWidgetRenderer` component:

```razor
@page "/mypage"
<DynamicWidgetRenderer PageRoute="/mypage" TenantId="@tenantId" />
```

### 2. Registering New Widgets

In `Program.cs` or during application startup, register widgets:

```csharp
await widgetCatalogService.RegisterWidgetAsync(
    "MyCustomWidget",
    typeof(MyCustomWidget),
    "My Custom Widget",
    "Description of my widget",
    """{"DefaultParam": "value"}"""
);
```

### 3. Using Feature Gates in API

#### Using Attribute:

```csharp
[HttpGet("export")]
[FeatureGate("ExportData")]
public async Task<IActionResult> ExportData()
{
    // This endpoint is only accessible if ExportData feature is enabled
    return Ok();
}
```

#### Manual Check:

```csharp
var tenant = await _tenantService.GetCurrentTenantAsync();
var isEnabled = await _featureGateService.IsFeatureEnabledAsync(tenant.Id, "FeatureKey");
if (!isEnabled)
{
    return Forbid();
}
```

### 4. Creating Custom Widgets

Create a new Razor component that accepts a `WidgetConfig` parameter:

```razor
@using WidgetHandler.Models

<div class="card">
    <div class="card-body">
        <h5>@Title</h5>
        <p>@Content</p>
    </div>
</div>

@code {
    [Parameter] public TenantPageWidget? WidgetConfig { get; set; }
    [Parameter] public string Title { get; set; } = "Default Title";
    [Parameter] public string Content { get; set; } = string.Empty;

    protected override void OnInitialized()
    {
        // Parse parameters from WidgetConfig.ParamsJson
        if (WidgetConfig != null && !string.IsNullOrEmpty(WidgetConfig.ParamsJson))
        {
            // Deserialize and apply parameters
        }
    }
}
```

Register it in `Program.cs` or `DatabaseSeeder.cs`.

## Admin Panel

### Widget Management (`/admin/widgets`)

- Select a tenant and page
- Add widgets to pages
- Configure widget parameters (JSON)
- Set display order
- Toggle visibility
- Edit or remove widgets

### Feature Management (`/admin/features`)

- Select a tenant
- Add features
- Enable/disable features
- Configure feature parameters

## Database Schema

### Tenants
- Stores tenant information (name, code, active status)

### Pages
- Defines available pages/routes in the application

### WidgetCatalog
- Registry of all available widgets
- Contains widget key, component type name, and metadata

### TenantPageWidget
- Links tenants, pages, and widgets
- Stores widget-specific parameters (JSON)
- Controls display order and visibility

### TenantFeature
- Feature flags per tenant
- Stores feature configuration (JSON)

## Security Considerations

1. **Widget Whitelist** - Only widgets registered in `WidgetCatalog` can be loaded
2. **Type Validation** - Widget types are validated before instantiation
3. **Feature Gates** - API endpoints protected by feature gates
4. **Audit Logging** - Widget loading and feature checks are logged

## Caching

- Widget configurations are cached in memory (10 minutes)
- Feature flags are cached (15 minutes)
- Cache is invalidated when configurations change
- For distributed scenarios, consider Redis cache

## Roadmap

- [x] Phase 1: Database models and structure
- [x] Phase 2: Widget catalog and registration
- [x] Phase 3: Dynamic component rendering
- [x] Phase 4: Feature gate service
- [x] Phase 5: Admin panel
- [x] Phase 6: Caching and invalidation
- [ ] Phase 7: Enhanced testing and documentation
- [ ] Phase 8: Redis cache support
- [ ] Phase 9: Widget preview in admin panel
- [ ] Phase 10: Version control for widget configurations

## License

This is a sample project for demonstration purposes.

