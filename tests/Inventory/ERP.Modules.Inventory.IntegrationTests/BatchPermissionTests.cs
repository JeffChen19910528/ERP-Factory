using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>Mirrors LotPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Batch endpoint is gated by an explicit Inventory.Batch.* permission policy.</summary>
public class BatchPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(BatchesController.Search), "Inventory.Batch.Read")]
    [InlineData(nameof(BatchesController.GetById), "Inventory.Batch.Read")]
    [InlineData(nameof(BatchesController.GetAvailability), "Inventory.Batch.Read")]
    [InlineData(nameof(BatchesController.GetHistory), "Inventory.Batch.Read")]
    [InlineData(nameof(BatchesController.GetReservations), "Inventory.Batch.Read")]
    [InlineData(nameof(BatchesController.Create), "Inventory.Batch.Create")]
    [InlineData(nameof(BatchesController.UpdateDetails), "Inventory.Batch.Update")]
    [InlineData(nameof(BatchesController.Quarantine), "Inventory.Batch.ManageStatus")]
    [InlineData(nameof(BatchesController.Release), "Inventory.Batch.ManageStatus")]
    [InlineData(nameof(BatchesController.Recall), "Inventory.Batch.ManageStatus")]
    [InlineData(nameof(BatchesController.Expire), "Inventory.Batch.ManageStatus")]
    [InlineData(nameof(BatchesController.Close), "Inventory.Batch.ManageStatus")]
    public void BatchesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BatchesController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(BatchesController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
