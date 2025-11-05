using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using WidgetHandler.Services;

namespace WidgetHandler.Attributes;

/// <summary>
/// Attribute to check if a feature is enabled for the current tenant before executing an action
/// </summary>
public class FeatureGateAttribute : ActionFilterAttribute
{
    private readonly string _featureKey;

    public FeatureGateAttribute(string featureKey)
    {
        _featureKey = featureKey;
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var tenantService = context.HttpContext.RequestServices.GetRequiredService<ITenantService>();
        var featureGateService = context.HttpContext.RequestServices.GetRequiredService<IFeatureGateService>();
        var logger = context.HttpContext.RequestServices.GetRequiredService<ILogger<FeatureGateAttribute>>();

        var tenant = await tenantService.GetCurrentTenantAsync();
        
        if (tenant == null)
        {
            context.Result = new UnauthorizedObjectResult(new { error = "Tenant not found" });
            logger.LogWarning("Feature gate check failed: Tenant not found");
            return;
        }

        var isEnabled = await featureGateService.IsFeatureEnabledAsync(tenant.Id, _featureKey);
        
        if (!isEnabled)
        {
            context.Result = new ForbidResult();
            logger.LogInformation("Feature gate check failed: Tenant={TenantId}, Feature={FeatureKey}", 
                tenant.Id, _featureKey);
            return;
        }

        await next();
    }
}

