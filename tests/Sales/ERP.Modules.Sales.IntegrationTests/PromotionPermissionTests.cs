using System.Reflection;
using ERP.Modules.Sales.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

/// <summary>
/// Verifies (via reflection over the controller actions, not a live HTTP call) that every Promotion
/// endpoint is gated by exactly the permission policy this feature specifies: Sales.Promotion.Read/
/// Create/Update/Activate/Deactivate/Archive. Expire and CreateNewVersion deliberately reuse the
/// Deactivate and Create policies respectively rather than minting two more permission codes the feature
/// spec never asked for - see PromotionsController's own doc comment. A regression here means an action
/// either lost its `[Authorize(Policy = ...)]` attribute entirely or drifted from the documented
/// permission code - mirrors CustomerPricePermissionTests' own style.
/// </summary>
public class PromotionPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(PromotionsController.Search), "Sales.Promotion.Read")]
    [InlineData(nameof(PromotionsController.GetById), "Sales.Promotion.Read")]
    [InlineData(nameof(PromotionsController.Create), "Sales.Promotion.Create")]
    [InlineData(nameof(PromotionsController.Update), "Sales.Promotion.Update")]
    [InlineData(nameof(PromotionsController.Activate), "Sales.Promotion.Activate")]
    [InlineData(nameof(PromotionsController.Deactivate), "Sales.Promotion.Deactivate")]
    [InlineData(nameof(PromotionsController.Expire), "Sales.Promotion.Deactivate")]
    [InlineData(nameof(PromotionsController.Archive), "Sales.Promotion.Archive")]
    [InlineData(nameof(PromotionsController.CreateNewVersion), "Sales.Promotion.Create")]
    public void PromotionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(PromotionsController), action).Should().Be(expectedPolicy);
}
