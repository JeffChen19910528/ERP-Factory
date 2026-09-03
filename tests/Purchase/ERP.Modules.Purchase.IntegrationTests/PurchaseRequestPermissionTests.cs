using System.Reflection;
using ERP.Modules.Purchase.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>Verifies (via reflection over controller actions, same approach as ImportExport's/Attachment's own permission tests) that every Purchase endpoint is gated by an explicit Purchase.* permission policy.</summary>
public class PurchaseRequestPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(PurchaseRequestsController.Search), "Purchase.PurchaseRequest.Read")]
    [InlineData(nameof(PurchaseRequestsController.GetById), "Purchase.PurchaseRequest.Read")]
    [InlineData(nameof(PurchaseRequestsController.Create), "Purchase.PurchaseRequest.Create")]
    [InlineData(nameof(PurchaseRequestsController.Submit), "Purchase.PurchaseRequest.Submit")]
    [InlineData(nameof(PurchaseRequestsController.Cancel), "Purchase.PurchaseRequest.Cancel")]
    public void PurchaseRequestsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(PurchaseRequestsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(PurchaseRequestsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
