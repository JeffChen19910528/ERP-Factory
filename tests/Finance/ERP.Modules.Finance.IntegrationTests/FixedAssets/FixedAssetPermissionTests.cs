using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.FixedAssets;

/// <summary>Mirrors AccountsPayablePermissionTests exactly - verifies (via reflection over controller actions)
/// that every Asset Category/Fixed Asset endpoint is gated by an explicit Finance.* permission policy
/// (13 total: 5 AssetCategory + 8 FixedAsset).</summary>
public class FixedAssetPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(AssetCategoriesController.Search), "Finance.AssetCategory.Read")]
    [InlineData(nameof(AssetCategoriesController.GetById), "Finance.AssetCategory.Read")]
    [InlineData(nameof(AssetCategoriesController.Create), "Finance.AssetCategory.Create")]
    [InlineData(nameof(AssetCategoriesController.Update), "Finance.AssetCategory.Update")]
    [InlineData(nameof(AssetCategoriesController.Activate), "Finance.AssetCategory.Activate")]
    [InlineData(nameof(AssetCategoriesController.Deactivate), "Finance.AssetCategory.Deactivate")]
    public void AssetCategoriesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(AssetCategoriesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(FixedAssetsController.Search), "Finance.FixedAsset.Read")]
    [InlineData(nameof(FixedAssetsController.GetById), "Finance.FixedAsset.Read")]
    [InlineData(nameof(FixedAssetsController.GetHistory), "Finance.FixedAsset.Read")]
    [InlineData(nameof(FixedAssetsController.Create), "Finance.FixedAsset.Create")]
    [InlineData(nameof(FixedAssetsController.Update), "Finance.FixedAsset.Update")]
    [InlineData(nameof(FixedAssetsController.Acquire), "Finance.FixedAsset.Acquire")]
    [InlineData(nameof(FixedAssetsController.AddAdditionalCost), "Finance.FixedAsset.Update")]
    [InlineData(nameof(FixedAssetsController.SubmitCapitalization), "Finance.FixedAsset.Capitalize")]
    [InlineData(nameof(FixedAssetsController.Transfer), "Finance.FixedAsset.Transfer")]
    [InlineData(nameof(FixedAssetsController.Revalue), "Finance.FixedAsset.Revalue")]
    [InlineData(nameof(FixedAssetsController.SubmitDisposal), "Finance.FixedAsset.Dispose")]
    public void FixedAssetsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(FixedAssetsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(typeof(AssetCategoriesController))]
    [InlineData(typeof(FixedAssetsController))]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy(Type controllerType)
    {
        var controllerActionMethods = controllerType
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
