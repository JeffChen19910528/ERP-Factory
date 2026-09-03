using System.Reflection;
using ERP.Modules.Barcode.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Barcode.IntegrationTests;

/// <summary>Reflection-based policy assertions across all three Barcode controllers - mirrors every prior
/// Foundation sprint's own PermissionTests exactly.</summary>
public class BarcodePermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(BarcodeTemplatesController.Search), "Barcode.Template.Read")]
    [InlineData(nameof(BarcodeTemplatesController.GetById), "Barcode.Template.Read")]
    [InlineData(nameof(BarcodeTemplatesController.Create), "Barcode.Template.Create")]
    [InlineData(nameof(BarcodeTemplatesController.Update), "Barcode.Template.Update")]
    [InlineData(nameof(BarcodeTemplatesController.Activate), "Barcode.Template.ChangeStatus")]
    [InlineData(nameof(BarcodeTemplatesController.Deactivate), "Barcode.Template.ChangeStatus")]
    [InlineData(nameof(BarcodeTemplatesController.Delete), "Barcode.Template.Delete")]
    public void BarcodeTemplatesController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BarcodeTemplatesController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(BarcodeDefinitionsController.Search), "Barcode.Definition.Read")]
    [InlineData(nameof(BarcodeDefinitionsController.GetById), "Barcode.Definition.Read")]
    [InlineData(nameof(BarcodeDefinitionsController.Create), "Barcode.Definition.Create")]
    [InlineData(nameof(BarcodeDefinitionsController.SetDefault), "Barcode.Definition.Update")]
    [InlineData(nameof(BarcodeDefinitionsController.ClearDefault), "Barcode.Definition.Update")]
    [InlineData(nameof(BarcodeDefinitionsController.Delete), "Barcode.Definition.Delete")]
    public void BarcodeDefinitionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BarcodeDefinitionsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(BarcodeOperationsController.Generate), "Barcode.Generate")]
    [InlineData(nameof(BarcodeOperationsController.Parse), "Barcode.Parse")]
    [InlineData(nameof(BarcodeOperationsController.Validate), "Barcode.Validate")]
    public void BarcodeOperationsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(BarcodeOperationsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(typeof(BarcodeTemplatesController))]
    [InlineData(typeof(BarcodeDefinitionsController))]
    [InlineData(typeof(BarcodeOperationsController))]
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
