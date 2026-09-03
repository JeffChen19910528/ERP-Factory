using System.Reflection;
using ERP.Modules.Sales.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call) that every Sales
/// Return endpoint is gated by exactly the permission policy this feature specifies:
/// Sales.Return.Create/Update/Submit, plus the inferred Read policy for query endpoints. There is
/// deliberately no Approve/Reject policy - those decisions go through the Workflow module's own API,
/// not this controller (see SalesReturnsController's own doc comment). A regression here means an
/// action either lost its `[Authorize(Policy = ...)]` attribute entirely or drifted from the
/// documented permission code.
/// </summary>
public class SalesReturnPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(SalesReturnsController.Search), "Sales.Return.Read")]
    [InlineData(nameof(SalesReturnsController.GetById), "Sales.Return.Read")]
    [InlineData(nameof(SalesReturnsController.GetDashboard), "Sales.Return.Read")]
    [InlineData(nameof(SalesReturnsController.Create), "Sales.Return.Create")]
    [InlineData(nameof(SalesReturnsController.Submit), "Sales.Return.Submit")]
    [InlineData(nameof(SalesReturnsController.Cancel), "Sales.Return.Update")]
    public void SalesReturnsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(SalesReturnsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void SalesReturnsController_Should_HaveNoApproveOrRejectAction()
    {
        var actionNames = typeof(SalesReturnsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(m => m.Name)
            .ToList();

        actionNames.Should().NotContain(["Approve", "Reject"], "approval decisions go through the Workflow module's own API, not this controller");
    }
}
