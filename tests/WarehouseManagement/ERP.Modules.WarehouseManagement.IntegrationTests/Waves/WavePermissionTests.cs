using System.Reflection;
using ERP.Modules.WarehouseManagement.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.WarehouseManagement.IntegrationTests.Waves;

/// <summary>Mirrors PickingPermissionTests exactly - reflection-based policy assertions for all 6 Wave
/// permissions (docs/specifications/usecases/warehouse/WavePicking.md's own Permission Matrix).</summary>
public class WavePermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(WavesController.Search), "WarehouseManagement.Wave.Read")]
    [InlineData(nameof(WavesController.GetById), "WarehouseManagement.Wave.Read")]
    [InlineData(nameof(WavesController.GetConsolidatedLines), "WarehouseManagement.Wave.Read")]
    [InlineData(nameof(WavesController.GetHistory), "WarehouseManagement.Wave.Read")]
    [InlineData(nameof(WavesController.Create), "WarehouseManagement.Wave.Create")]
    [InlineData(nameof(WavesController.Generate), "WarehouseManagement.Wave.Generate")]
    [InlineData(nameof(WavesController.ChangePriority), "WarehouseManagement.Wave.ChangePriority")]
    [InlineData(nameof(WavesController.Release), "WarehouseManagement.Wave.Release")]
    [InlineData(nameof(WavesController.Cancel), "WarehouseManagement.Wave.Cancel")]
    public void WavesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(WavesController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(WavesController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
