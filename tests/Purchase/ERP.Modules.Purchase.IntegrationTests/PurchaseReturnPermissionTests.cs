using System.Reflection;
using ERP.Modules.Purchase.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>Mirrors GoodsReceiptPermissionTests exactly - verifies (via reflection over controller
/// actions) that every Purchase Return endpoint is gated by an explicit Purchase.PurchaseReturn.*
/// permission policy.</summary>
public class PurchaseReturnPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(PurchaseReturnsController.Search), "Purchase.PurchaseReturn.Read")]
    [InlineData(nameof(PurchaseReturnsController.GetById), "Purchase.PurchaseReturn.Read")]
    [InlineData(nameof(PurchaseReturnsController.Create), "Purchase.PurchaseReturn.Create")]
    [InlineData(nameof(PurchaseReturnsController.Submit), "Purchase.PurchaseReturn.Submit")]
    [InlineData(nameof(PurchaseReturnsController.Complete), "Purchase.PurchaseReturn.Complete")]
    [InlineData(nameof(PurchaseReturnsController.Cancel), "Purchase.PurchaseReturn.Cancel")]
    [InlineData(nameof(PurchaseReturnsController.GetRemainingReturnLines), "Purchase.PurchaseReturn.Read")]
    public void PurchaseReturnsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(PurchaseReturnsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(PurchaseReturnsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
