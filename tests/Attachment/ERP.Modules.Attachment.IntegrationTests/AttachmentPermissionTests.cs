using System.Reflection;
using ERP.Modules.Attachment.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Attachment.IntegrationTests;

/// <summary>Verifies (via reflection over controller actions, same approach as ImportExport's ImportExportPermissionTests) that every Attachment endpoint is gated by an explicit Attachment.* permission policy.</summary>
public class AttachmentPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(AttachmentsController.Upload), "Attachment.File.Upload")]
    [InlineData(nameof(AttachmentsController.UploadVersion), "Attachment.File.Upload")]
    [InlineData(nameof(AttachmentsController.Download), "Attachment.File.Download")]
    [InlineData(nameof(AttachmentsController.GetByEntity), "Attachment.File.Read")]
    [InlineData(nameof(AttachmentsController.GetVersions), "Attachment.File.Read")]
    [InlineData(nameof(AttachmentsController.Delete), "Attachment.File.Delete")]
    public void AttachmentsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(AttachmentsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(AttachmentsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
