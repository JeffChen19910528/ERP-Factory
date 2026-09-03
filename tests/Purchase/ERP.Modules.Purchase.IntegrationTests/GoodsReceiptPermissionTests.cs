using System.Reflection;
using ERP.Modules.Purchase.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>Mirrors PurchaseOrderPermissionTests exactly - verifies (via reflection over controller
/// actions) that every Goods Receipt endpoint is gated by an explicit Purchase.GoodsReceipt.* permission
/// policy.</summary>
public class GoodsReceiptPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(GoodsReceiptsController.Search), "Purchase.GoodsReceipt.Read")]
    [InlineData(nameof(GoodsReceiptsController.GetById), "Purchase.GoodsReceipt.Read")]
    [InlineData(nameof(GoodsReceiptsController.Create), "Purchase.GoodsReceipt.Create")]
    [InlineData(nameof(GoodsReceiptsController.RecordInspection), "Purchase.GoodsReceipt.Create")]
    [InlineData(nameof(GoodsReceiptsController.Submit), "Purchase.GoodsReceipt.Submit")]
    [InlineData(nameof(GoodsReceiptsController.Cancel), "Purchase.GoodsReceipt.Cancel")]
    [InlineData(nameof(GoodsReceiptsController.GetRemainingLines), "Purchase.GoodsReceipt.Read")]
    public void GoodsReceiptsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(GoodsReceiptsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(GoodsReceiptsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
