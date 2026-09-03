using System.Reflection;
using ERP.Modules.ImportExport.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.ImportExport.IntegrationTests;

/// <summary>Verifies (via reflection over controller actions, same approach as Reporting's ReportingPermissionTests) that every ImportExport endpoint is gated by an explicit ImportExport.* permission policy.</summary>
public class ImportExportPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(ImportsController.Upload), "ImportExport.Import.Upload")]
    [InlineData(nameof(ImportsController.GetById), "ImportExport.Import.Read")]
    [InlineData(nameof(ImportsController.Validate), "ImportExport.Import.Validate")]
    [InlineData(nameof(ImportsController.GetValidationReport), "ImportExport.Import.Read")]
    [InlineData(nameof(ImportsController.GetErrorReport), "ImportExport.Import.Read")]
    [InlineData(nameof(ImportsController.Commit), "ImportExport.Import.Commit")]
    [InlineData(nameof(ImportsController.Rollback), "ImportExport.Import.Rollback")]
    public void ImportsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(ImportsController), action).Should().Be(expectedPolicy);

    [Theory]
    [InlineData(nameof(ExportsController.GetById), "ImportExport.Export.Read")]
    [InlineData(nameof(ExportsController.Download), "ImportExport.Export.Read")]
    [InlineData(nameof(ExportsController.Run), "ImportExport.Export.Run")]
    [InlineData(nameof(ExportsController.RunAsync), "ImportExport.Export.Run")]
    public void ExportsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(ExportsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = new[] { typeof(ImportsController), typeof(ExportsController) }
            .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
