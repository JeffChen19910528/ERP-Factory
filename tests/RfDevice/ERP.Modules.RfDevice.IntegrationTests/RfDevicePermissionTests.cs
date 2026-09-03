using System.Reflection;
using ERP.Modules.RfDevice.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.RfDevice.IntegrationTests;

/// <summary>Reflection-based policy assertions across all three RF Device controllers - mirrors every
/// prior Foundation sprint's own PermissionTests exactly.</summary>
public class RfDevicePermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(RfDevicesController.Search), "RfDevice.Device.Read")]
    [InlineData(nameof(RfDevicesController.GetById), "RfDevice.Device.Read")]
    [InlineData(nameof(RfDevicesController.GetOnlineStatus), "RfDevice.Session.Read")]
    [InlineData(nameof(RfDevicesController.Register), "RfDevice.Device.Register")]
    [InlineData(nameof(RfDevicesController.Update), "RfDevice.Device.Update")]
    [InlineData(nameof(RfDevicesController.Activate), "RfDevice.Device.ChangeStatus")]
    [InlineData(nameof(RfDevicesController.Deactivate), "RfDevice.Device.ChangeStatus")]
    [InlineData(nameof(RfDevicesController.Retire), "RfDevice.Device.ChangeStatus")]
    [InlineData(nameof(RfDevicesController.Assign), "RfDevice.Device.Assign")]
    [InlineData(nameof(RfDevicesController.Unassign), "RfDevice.Device.Unassign")]
    public void RfDevicesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(RfDevicesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(RfDeviceSessionsController.Search), "RfDevice.Session.Read")]
    [InlineData(nameof(RfDeviceSessionsController.Login), "RfDevice.Session.Login")]
    [InlineData(nameof(RfDeviceSessionsController.Logout), "RfDevice.Session.Logout")]
    [InlineData(nameof(RfDeviceSessionsController.Heartbeat), "RfDevice.Session.Heartbeat")]
    public void RfDeviceSessionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(RfDeviceSessionsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(RfScanCommandsController.Search), "RfDevice.Scan.Read")]
    [InlineData(nameof(RfScanCommandsController.GetById), "RfDevice.Scan.Read")]
    [InlineData(nameof(RfScanCommandsController.Submit), "RfDevice.Scan.Submit")]
    [InlineData(nameof(RfScanCommandsController.Sync), "RfDevice.Scan.Sync")]
    public void RfScanCommandsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(RfScanCommandsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(typeof(RfDevicesController))]
    [InlineData(typeof(RfDeviceSessionsController))]
    [InlineData(typeof(RfScanCommandsController))]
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
