using Microsoft.AspNetCore.Mvc;
using WidgetHandler.Attributes;
using WidgetHandler.Services;

namespace WidgetHandler.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ApiController : ControllerBase
{
    private readonly IFeatureGateService _featureGateService;
    private readonly ITenantService _tenantService;
    private readonly ILogger<ApiController> _logger;

    public ApiController(
        IFeatureGateService featureGateService,
        ITenantService tenantService,
        ILogger<ApiController> logger)
    {
        _featureGateService = featureGateService;
        _tenantService = tenantService;
        _logger = logger;
    }

    /// <summary>
    /// Example endpoint that uses FeatureGate attribute
    /// </summary>
    [HttpGet("export")]
    [FeatureGate("ExportData")]
    public async Task<IActionResult> ExportData()
    {
        var tenant = await _tenantService.GetCurrentTenantAsync();
        
        return Ok(new
        {
            message = "Data export feature is enabled",
            tenant = tenant?.Name,
            data = new[] { "Item 1", "Item 2", "Item 3" }
        });
    }

    /// <summary>
    /// Example endpoint that manually checks feature gate
    /// </summary>
    [HttpGet("reports")]
    public async Task<IActionResult> GetReports()
    {
        var tenant = await _tenantService.GetCurrentTenantAsync();
        
        if (tenant == null)
        {
            return Unauthorized(new { error = "Tenant not found" });
        }

        var isEnabled = await _featureGateService.IsFeatureEnabledAsync(tenant.Id, "AdvancedReports");
        
        if (!isEnabled)
        {
            return Forbid("AdvancedReports feature is not enabled for this tenant");
        }

        return Ok(new
        {
            message = "Advanced reports",
            tenant = tenant.Name,
            reports = new[]
            {
                new { id = 1, name = "Sales Report", date = DateTime.UtcNow },
                new { id = 2, name = "Customer Report", date = DateTime.UtcNow }
            }
        });
    }

    /// <summary>
    /// Get tenant information
    /// </summary>
    [HttpGet("tenant")]
    public async Task<IActionResult> GetTenant()
    {
        var tenant = await _tenantService.GetCurrentTenantAsync();
        
        if (tenant == null)
        {
            return NotFound(new { error = "Tenant not found" });
        }

        return Ok(new
        {
            id = tenant.Id,
            name = tenant.Name,
            code = tenant.Code
        });
    }
}

