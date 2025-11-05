using Microsoft.EntityFrameworkCore;
using WidgetHandler.Data;
using WidgetHandler.Models;
using WidgetHandler.Services;

namespace WidgetHandler.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(ApplicationDbContext context, IWidgetCatalogService widgetCatalogService)
    {
        // Check if database exists and has tables but no migration history
        var canConnect = await context.Database.CanConnectAsync();
        var migrationHistoryExists = false;
        
        if (canConnect)
        {
            try
            {
                // Check if __EFMigrationsHistory table exists
                var connection = context.Database.GetDbConnection();
                await connection.OpenAsync();
                using var command = connection.CreateCommand();
                command.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name='__EFMigrationsHistory';";
                var result = await command.ExecuteScalarAsync();
                migrationHistoryExists = Convert.ToInt32(result) > 0;
                await connection.CloseAsync();
            }
            catch
            {
                // If we can't check, assume migration history doesn't exist
                migrationHistoryExists = false;
            }
        }

        // If database exists but migration history doesn't, mark the initial migration as applied
        if (canConnect && !migrationHistoryExists)
        {
            try
            {
                var connection = context.Database.GetDbConnection();
                await connection.OpenAsync();
                
                // Create migration history table
                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText = @"
                        CREATE TABLE IF NOT EXISTS __EFMigrationsHistory (
                            MigrationId TEXT NOT NULL CONSTRAINT PK___EFMigrationsHistory PRIMARY KEY,
                            ProductVersion TEXT NOT NULL
                        );
                    ";
                    await cmd.ExecuteNonQueryAsync();
                }
                
                // Mark initial migration as applied
                using (var cmd = connection.CreateCommand())
                {
                    cmd.CommandText = @"
                        INSERT OR IGNORE INTO __EFMigrationsHistory (MigrationId, ProductVersion)
                        VALUES ('20240101000000_InitialCreate', '8.0.0');
                    ";
                    await cmd.ExecuteNonQueryAsync();
                }
                
                await connection.CloseAsync();
            }
            catch
            {
                // If marking fails, continue with normal migration
            }
        }

        // Ensure database is created and migrations are applied
        await context.Database.MigrateAsync();

        // Seed Tenants
        if (!context.Tenants.Any())
        {
            var tenants = new[]
            {
                new Tenant { Name = "Default Tenant", Code = "default", IsActive = true, CreatedAt = DateTime.UtcNow },
                new Tenant { Name = "Acme Corporation", Code = "acme", IsActive = true, CreatedAt = DateTime.UtcNow },
                new Tenant { Name = "TechStart Inc", Code = "techstart", IsActive = true, CreatedAt = DateTime.UtcNow }
            };
            context.Tenants.AddRange(tenants);
            await context.SaveChangesAsync();
        }

        // Seed Pages
        if (!context.Pages.Any())
        {
            var pages = new[]
            {
                new Page { Name = "Dashboard", Route = "/dashboard", Description = "Main dashboard page", IsActive = true, CreatedAt = DateTime.UtcNow },
                new Page { Name = "Analytics", Route = "/analytics", Description = "Analytics page", IsActive = true, CreatedAt = DateTime.UtcNow },
                new Page { Name = "Reports", Route = "/reports", Description = "Reports page", IsActive = true, CreatedAt = DateTime.UtcNow }
            };
            context.Pages.AddRange(pages);
            await context.SaveChangesAsync();
        }

        // Register Widgets in Catalog
        await widgetCatalogService.InitializeCatalogAsync();
        
        // Register widget components
        await widgetCatalogService.RegisterWidgetAsync(
            "ChartWidget",
            typeof(WidgetHandler.Components.Widgets.ChartWidget),
            "Chart Widget",
            "A customizable chart widget",
            """{"Title": "Sample Chart", "ChartType": "line", "Height": "300px"}"""
        );

        await widgetCatalogService.RegisterWidgetAsync(
            "TableWidget",
            typeof(WidgetHandler.Components.Widgets.TableWidget),
            "Table Widget",
            "A data table widget",
            """{"Title": "Sample Table", "Headers": ["Name", "Value"], "DataRows": [["Item 1", "100"], ["Item 2", "200"]]}"""
        );

        await widgetCatalogService.RegisterWidgetAsync(
            "PanelWidget",
            typeof(WidgetHandler.Components.Widgets.PanelWidget),
            "Panel Widget",
            "A customizable panel widget",
            """{"Title": "Information Panel", "Content": "This is a sample panel widget.", "Description": "Panel description"}"""
        );

        await widgetCatalogService.RegisterWidgetAsync(
            "StatCardWidget",
            typeof(WidgetHandler.Components.Widgets.StatCardWidget),
            "Stat Card Widget",
            "A statistic card widget",
            """{"Label": "Total Users", "Value": "1,234", "ChangeText": "+12%", "Icon": "bi bi-people"}"""
        );

        // Seed TenantPageWidgets for default tenant
        var defaultTenant = await context.Tenants.FirstOrDefaultAsync(t => t.Code == "default");
        var dashboardPage = await context.Pages.FirstOrDefaultAsync(p => p.Route == "/dashboard");
        
        if (defaultTenant != null && dashboardPage != null && !context.TenantPageWidgets.Any())
        {
            var chartWidget = await context.WidgetCatalogs.FirstOrDefaultAsync(w => w.WidgetKey == "ChartWidget");
            var statWidget = await context.WidgetCatalogs.FirstOrDefaultAsync(w => w.WidgetKey == "StatCardWidget");
            var tableWidget = await context.WidgetCatalogs.FirstOrDefaultAsync(w => w.WidgetKey == "TableWidget");
            var panelWidget = await context.WidgetCatalogs.FirstOrDefaultAsync(w => w.WidgetKey == "PanelWidget");

            var widgets = new List<TenantPageWidget>();

            if (statWidget != null)
            {
                widgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = dashboardPage.Id,
                    WidgetCatalogId = statWidget.Id,
                    DisplayOrder = 1,
                    IsVisible = true,
                    ParamsJson = """{"Label": "Total Revenue", "Value": "$45,231", "ChangeText": "+20.1%", "ChangeClass": "text-success", "Icon": "bi bi-currency-dollar"}""",
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (chartWidget != null)
            {
                // Sales Chart - Line Chart with monthly data
                widgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = dashboardPage.Id,
                    WidgetCatalogId = chartWidget.Id,
                    DisplayOrder = 2,
                    IsVisible = true,
                    ParamsJson = """{"Title": "Monthly Sales", "ChartType": "line", "Height": "400px", "Description": "Sales performance over the last 6 months", "DataJson": "{\"labels\": [\"Jan\", \"Feb\", \"Mar\", \"Apr\", \"May\", \"Jun\"], \"datasets\": [{\"label\": \"Sales ($)\", \"data\": [12500, 19000, 15000, 22000, 18000, 25000], \"borderColor\": \"rgb(75, 192, 192)\", \"backgroundColor\": \"rgba(75, 192, 192, 0.2)\", \"tension\": 0.1}]}"}""",
                    CreatedAt = DateTime.UtcNow
                });

                // Revenue Chart - Bar Chart
                widgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = dashboardPage.Id,
                    WidgetCatalogId = chartWidget.Id,
                    DisplayOrder = 5,
                    IsVisible = true,
                    ParamsJson = """{"Title": "Revenue by Product", "ChartType": "bar", "Height": "350px", "Description": "Revenue breakdown by product category", "DataJson": "{\"labels\": [\"Product A\", \"Product B\", \"Product C\", \"Product D\", \"Product E\"], \"datasets\": [{\"label\": \"Revenue ($)\", \"data\": [45000, 32000, 28000, 35000, 41000], \"backgroundColor\": [\"rgba(54, 162, 235, 0.6)\", \"rgba(255, 99, 132, 0.6)\", \"rgba(255, 206, 86, 0.6)\", \"rgba(75, 192, 192, 0.6)\", \"rgba(153, 102, 255, 0.6)\"]}]}"}""",
                    CreatedAt = DateTime.UtcNow
                });

                // User Growth Chart - Line Chart with multiple datasets
                widgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = dashboardPage.Id,
                    WidgetCatalogId = chartWidget.Id,
                    DisplayOrder = 6,
                    IsVisible = true,
                    ParamsJson = """{"Title": "User Growth", "ChartType": "line", "Height": "350px", "Description": "New users vs returning users over time", "DataJson": "{\"labels\": [\"Week 1\", \"Week 2\", \"Week 3\", \"Week 4\", \"Week 5\", \"Week 6\"], \"datasets\": [{\"label\": \"New Users\", \"data\": [120, 190, 150, 220, 180, 250], \"borderColor\": \"rgb(75, 192, 192)\", \"backgroundColor\": \"rgba(75, 192, 192, 0.2)\"}, {\"label\": \"Returning Users\", \"data\": [450, 520, 480, 550, 510, 580], \"borderColor\": \"rgb(255, 99, 132)\", \"backgroundColor\": \"rgba(255, 99, 132, 0.2)\"}]}"}""",
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (tableWidget != null)
            {
                widgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = dashboardPage.Id,
                    WidgetCatalogId = tableWidget.Id,
                    DisplayOrder = 3,
                    IsVisible = true,
                    ParamsJson = """{"Title": "Recent Orders", "Headers": ["Order ID", "Customer", "Amount", "Status"], "DataRows": [["#12345", "John Doe", "$299.99", "Completed"], ["#12346", "Jane Smith", "$149.50", "Pending"], ["#12347", "Bob Johnson", "$89.99", "Completed"]]}""",
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (panelWidget != null)
            {
                widgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = dashboardPage.Id,
                    WidgetCatalogId = panelWidget.Id,
                    DisplayOrder = 4,
                    IsVisible = true,
                    ParamsJson = """{"Title": "Welcome", "Content": "Welcome to your dashboard! This is a dynamically configured panel widget.", "Description": "You can customize this panel through the admin interface."}""",
                    CreatedAt = DateTime.UtcNow
                });
            }

            context.TenantPageWidgets.AddRange(widgets);
            await context.SaveChangesAsync();
        }

        // Seed additional chart widgets for Analytics page
        var analyticsPage = await context.Pages.FirstOrDefaultAsync(p => p.Route == "/analytics");
        if (defaultTenant != null && analyticsPage != null && !context.TenantPageWidgets.Any(tpw => tpw.TenantId == defaultTenant.Id && tpw.PageId == analyticsPage.Id))
        {
            var chartWidget = await context.WidgetCatalogs.FirstOrDefaultAsync(w => w.WidgetKey == "ChartWidget");
            var analyticsWidgets = new List<TenantPageWidget>();

            if (chartWidget != null)
            {
                // Traffic Sources - Doughnut Chart
                analyticsWidgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = analyticsPage.Id,
                    WidgetCatalogId = chartWidget.Id,
                    DisplayOrder = 1,
                    IsVisible = true,
                    ParamsJson = """{"Title": "Traffic Sources", "ChartType": "doughnut", "Height": "400px", "Description": "Distribution of website traffic by source", "DataJson": "{\"labels\": [\"Organic Search\", \"Direct\", \"Social Media\", \"Email\", \"Referral\"], \"datasets\": [{\"label\": \"Traffic (\", \"data\": [45, 25, 15, 10, 5], \"backgroundColor\": [\"rgba(54, 162, 235, 0.8)\", \"rgba(255, 99, 132, 0.8)\", \"rgba(255, 206, 86, 0.8)\", \"rgba(75, 192, 192, 0.8)\", \"rgba(153, 102, 255, 0.8)\"]}]}"}""",
                    CreatedAt = DateTime.UtcNow
                });

                // Page Views - Area Chart (line with fill)
                analyticsWidgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = analyticsPage.Id,
                    WidgetCatalogId = chartWidget.Id,
                    DisplayOrder = 2,
                    IsVisible = true,
                    ParamsJson = """{"Title": "Daily Page Views", "ChartType": "line", "Height": "400px", "Description": "Page views trend over the last 7 days", "DataJson": "{\"labels\": [\"Mon\", \"Tue\", \"Wed\", \"Thu\", \"Fri\", \"Sat\", \"Sun\"], \"datasets\": [{\"label\": \"Page Views\", \"data\": [3200, 4100, 3800, 4500, 5200, 4800, 5500], \"borderColor\": \"rgb(54, 162, 235)\", \"backgroundColor\": \"rgba(54, 162, 235, 0.5)\", \"fill\": true, \"tension\": 0.4}]}"}""",
                    CreatedAt = DateTime.UtcNow
                });

                // Conversion Rate - Bar Chart
                analyticsWidgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = analyticsPage.Id,
                    WidgetCatalogId = chartWidget.Id,
                    DisplayOrder = 3,
                    IsVisible = true,
                    ParamsJson = """{"Title": "Conversion Rate by Campaign", "ChartType": "bar", "Height": "350px", "Description": "Conversion rates for different marketing campaigns", "DataJson": "{\"labels\": [\"Campaign A\", \"Campaign B\", \"Campaign C\", \"Campaign D\"], \"datasets\": [{\"label\": \"Conversion Rate (%)\", \"data\": [3.2, 4.5, 2.8, 5.1], \"backgroundColor\": [\"rgba(75, 192, 192, 0.8)\", \"rgba(54, 162, 235, 0.8)\", \"rgba(255, 206, 86, 0.8)\", \"rgba(255, 99, 132, 0.8)\"]}]}"}""",
                    CreatedAt = DateTime.UtcNow
                });

                // Bounce Rate - Line Chart
                analyticsWidgets.Add(new TenantPageWidget
                {
                    TenantId = defaultTenant.Id,
                    PageId = analyticsPage.Id,
                    WidgetCatalogId = chartWidget.Id,
                    DisplayOrder = 4,
                    IsVisible = true,
                    ParamsJson = """{"Title": "Bounce Rate Trend", "ChartType": "line", "Height": "350px", "Description": "Bounce rate percentage over the last 12 months", "DataJson": "{\"labels\": [\"Jan\", \"Feb\", \"Mar\", \"Apr\", \"May\", \"Jun\", \"Jul\", \"Aug\", \"Sep\", \"Oct\", \"Nov\", \"Dec\"], \"datasets\": [{\"label\": \"Bounce Rate (%)\", \"data\": [42, 38, 35, 40, 33, 30, 32, 28, 25, 27, 24, 22], \"borderColor\": \"rgb(255, 99, 132)\", \"backgroundColor\": \"rgba(255, 99, 132, 0.2)\", \"tension\": 0.3}]}"}""",
                    CreatedAt = DateTime.UtcNow
                });
            }

            if (analyticsWidgets.Any())
            {
                context.TenantPageWidgets.AddRange(analyticsWidgets);
                await context.SaveChangesAsync();
            }
        }

        // Seed TenantFeatures
        if (defaultTenant != null && !context.TenantFeatures.Any())
        {
            var features = new[]
            {
                new TenantFeature
                {
                    TenantId = defaultTenant.Id,
                    FeatureKey = "ExportData",
                    IsEnabled = true,
                    CreatedAt = DateTime.UtcNow
                },
                new TenantFeature
                {
                    TenantId = defaultTenant.Id,
                    FeatureKey = "AdvancedReports",
                    IsEnabled = true,
                    CreatedAt = DateTime.UtcNow
                },
                new TenantFeature
                {
                    TenantId = defaultTenant.Id,
                    FeatureKey = "EmailNotifications",
                    IsEnabled = false,
                    CreatedAt = DateTime.UtcNow
                }
            };
            context.TenantFeatures.AddRange(features);
            await context.SaveChangesAsync();
        }
    }
}

