using System.Reflection;
using ERP.Modules.Purchase.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Purchase.IntegrationTests;

/// <summary>Mirrors PurchaseRequestPermissionTests exactly - verifies (via reflection over controller actions) that every RFQ endpoint is gated by an explicit Purchase.Rfq.* permission policy.</summary>
public class RfqPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(RfqsController.Search), "Purchase.Rfq.Read")]
    [InlineData(nameof(RfqsController.GetById), "Purchase.Rfq.Read")]
    [InlineData(nameof(RfqsController.Create), "Purchase.Rfq.Create")]
    [InlineData(nameof(RfqsController.InviteSupplier), "Purchase.Rfq.Invite")]
    [InlineData(nameof(RfqsController.RemoveSupplier), "Purchase.Rfq.Invite")]
    [InlineData(nameof(RfqsController.Send), "Purchase.Rfq.Send")]
    [InlineData(nameof(RfqsController.Close), "Purchase.Rfq.Close")]
    [InlineData(nameof(RfqsController.Cancel), "Purchase.Rfq.Cancel")]
    [InlineData(nameof(RfqsController.Revise), "Purchase.Rfq.Revise")]
    public void RfqsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(RfqsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(RfqsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
