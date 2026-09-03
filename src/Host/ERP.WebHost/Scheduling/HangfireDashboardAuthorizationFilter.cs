using ERP.BuildingBlocks.Security.Claims;
using Hangfire.Dashboard;

namespace ERP.WebHost.Scheduling;

/// <summary>
/// Gates the Hangfire dashboard (<c>/hangfire</c>) behind the platform's existing JWT + permission-based
/// authorization (security-standard.md's PBAC model, "Module.Resource.Action" format) instead of leaving it
/// publicly reachable. Requires the caller to be authenticated and hold <c>Scheduler.Dashboard.View</c>,
/// resolved the same way <c>PermissionAuthorizationHandler</c> resolves every other permission claim.
/// </summary>
public sealed class HangfireDashboardAuthorizationFilter : IDashboardAuthorizationFilter
{
    public const string ViewDashboardPermission = "Scheduler.Dashboard.View";

    public bool Authorize(DashboardContext context)
    {
        var httpContext = context.GetHttpContext();
        var user = httpContext.User;

        if (user.Identity is not { IsAuthenticated: true })
        {
            return false;
        }

        return user.Claims.Any(claim =>
            claim.Type == ErpClaimTypes.Permission &&
            string.Equals(claim.Value, ViewDashboardPermission, StringComparison.OrdinalIgnoreCase));
    }
}
