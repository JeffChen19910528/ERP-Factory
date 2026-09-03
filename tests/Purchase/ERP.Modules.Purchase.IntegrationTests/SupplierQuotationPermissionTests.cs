using System.Reflection;
using ERP.Modules.Purchase.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>Mirrors RfqPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Supplier Quotation endpoint is gated by an explicit Purchase.SupplierQuotation.* permission
/// policy.</summary>
public class SupplierQuotationPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(SupplierQuotationsController.Search), "Purchase.SupplierQuotation.Read")]
    [InlineData(nameof(SupplierQuotationsController.GetById), "Purchase.SupplierQuotation.Read")]
    [InlineData(nameof(SupplierQuotationsController.Create), "Purchase.SupplierQuotation.Create")]
    [InlineData(nameof(SupplierQuotationsController.Submit), "Purchase.SupplierQuotation.Submit")]
    [InlineData(nameof(SupplierQuotationsController.Cancel), "Purchase.SupplierQuotation.Cancel")]
    [InlineData(nameof(SupplierQuotationsController.Revise), "Purchase.SupplierQuotation.Revise")]
    [InlineData(nameof(SupplierQuotationsController.Compare), "Purchase.SupplierQuotation.Read")]
    public void SupplierQuotationsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(SupplierQuotationsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(SupplierQuotationsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
