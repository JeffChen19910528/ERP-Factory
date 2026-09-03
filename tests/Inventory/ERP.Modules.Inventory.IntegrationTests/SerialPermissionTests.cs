using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>Mirrors BatchPermissionTests exactly - verifies (via reflection over controller actions) that
/// every Serial endpoint is gated by an explicit Inventory.Serial.* permission policy.</summary>
public class SerialPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(SerialsController.Search), "Inventory.Serial.Read")]
    [InlineData(nameof(SerialsController.GetById), "Inventory.Serial.Read")]
    [InlineData(nameof(SerialsController.GetAvailability), "Inventory.Serial.Read")]
    [InlineData(nameof(SerialsController.GetHistory), "Inventory.Serial.Read")]
    [InlineData(nameof(SerialsController.GetReservations), "Inventory.Serial.Read")]
    [InlineData(nameof(SerialsController.Create), "Inventory.Serial.Create")]
    [InlineData(nameof(SerialsController.UpdateDetails), "Inventory.Serial.Update")]
    [InlineData(nameof(SerialsController.Quarantine), "Inventory.Serial.ManageStatus")]
    [InlineData(nameof(SerialsController.Release), "Inventory.Serial.ManageStatus")]
    [InlineData(nameof(SerialsController.Recall), "Inventory.Serial.ManageStatus")]
    [InlineData(nameof(SerialsController.Expire), "Inventory.Serial.ManageStatus")]
    [InlineData(nameof(SerialsController.Close), "Inventory.Serial.ManageStatus")]
    public void SerialsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(SerialsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(SerialsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
