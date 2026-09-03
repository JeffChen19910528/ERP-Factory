using System.Reflection;
using ERP.Modules.Sales.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call) that every Invoice
/// Request endpoint is gated by exactly the permission policy this feature specifies:
/// Sales.InvoiceRequest.Read/Create/Submit/Cancel. There is deliberately no Approve/Reject policy -
/// those decisions go through the Workflow module's own API, not this controller (see
/// InvoiceRequestsController's own doc comment). A regression here means an action either lost its
/// `[Authorize(Policy = ...)]` attribute entirely or drifted from the documented permission code.
/// </summary>
public class InvoiceRequestPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(InvoiceRequestsController.Search), "Sales.InvoiceRequest.Read")]
    [InlineData(nameof(InvoiceRequestsController.GetById), "Sales.InvoiceRequest.Read")]
    [InlineData(nameof(InvoiceRequestsController.Create), "Sales.InvoiceRequest.Create")]
    [InlineData(nameof(InvoiceRequestsController.Submit), "Sales.InvoiceRequest.Submit")]
    [InlineData(nameof(InvoiceRequestsController.Cancel), "Sales.InvoiceRequest.Cancel")]
    public void InvoiceRequestsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(InvoiceRequestsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void InvoiceRequestsController_Should_HaveNoApproveOrRejectAction()
    {
        var actionNames = typeof(InvoiceRequestsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Select(m => m.Name)
            .ToList();

        actionNames.Should().NotContain(["Approve", "Reject"], "approval decisions go through the Workflow module's own API, not this controller");
    }
}
