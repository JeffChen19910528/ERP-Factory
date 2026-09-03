using System.Reflection;
using ERP.Modules.Sales.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call) that every Customer
/// Pricing endpoint is gated by exactly the permission policy this feature specifies:
/// Sales.CustomerPricing.Read/Create/Update/Activate/Deactivate/Archive. A regression here means an
/// action either lost its `[Authorize(Policy = ...)]` attribute entirely or drifted from the documented
/// permission code - the same reflection style InvoiceRequestPermissionTests established.
/// </summary>
public class CustomerPricePermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(CustomerPricesController.Search), "Sales.CustomerPricing.Read")]
    [InlineData(nameof(CustomerPricesController.GetById), "Sales.CustomerPricing.Read")]
    [InlineData(nameof(CustomerPricesController.Create), "Sales.CustomerPricing.Create")]
    [InlineData(nameof(CustomerPricesController.Update), "Sales.CustomerPricing.Update")]
    [InlineData(nameof(CustomerPricesController.Activate), "Sales.CustomerPricing.Activate")]
    [InlineData(nameof(CustomerPricesController.Deactivate), "Sales.CustomerPricing.Deactivate")]
    [InlineData(nameof(CustomerPricesController.Archive), "Sales.CustomerPricing.Archive")]
    public void CustomerPricesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CustomerPricesController), action).Should().Be(expectedPolicy);
}
