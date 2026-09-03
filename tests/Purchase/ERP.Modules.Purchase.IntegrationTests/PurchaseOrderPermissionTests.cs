using System.Reflection;
using ERP.Modules.Purchase.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>Mirrors SupplierQuotationPermissionTests exactly - verifies (via reflection over controller
/// actions) that every Purchase Order endpoint is gated by an explicit Purchase.PurchaseOrder.* permission
/// policy.</summary>
public class PurchaseOrderPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(PurchaseOrdersController.Search), "Purchase.PurchaseOrder.Read")]
    [InlineData(nameof(PurchaseOrdersController.GetById), "Purchase.PurchaseOrder.Read")]
    [InlineData(nameof(PurchaseOrdersController.Create), "Purchase.PurchaseOrder.Create")]
    [InlineData(nameof(PurchaseOrdersController.CreateManual), "Purchase.PurchaseOrder.Create")]
    [InlineData(nameof(PurchaseOrdersController.Submit), "Purchase.PurchaseOrder.Submit")]
    [InlineData(nameof(PurchaseOrdersController.Cancel), "Purchase.PurchaseOrder.Cancel")]
    [InlineData(nameof(PurchaseOrdersController.Revise), "Purchase.PurchaseOrder.Revise")]
    [InlineData(nameof(PurchaseOrdersController.GetOutstandingLines), "Purchase.PurchaseOrder.Read")]
    public void PurchaseOrdersController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(PurchaseOrdersController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(PurchaseOrdersController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
