using System.Reflection;
using ERP.Modules.Inventory.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Inventory.IntegrationTests;

/// <summary>Mirrors ReservationPermissionTests exactly - verifies (via reflection over controller actions)
/// that every InventoryTransactionsController endpoint is gated by an explicit Inventory.Transaction.*
/// permission policy, distinct from the pre-existing consumer-named Sales.Inventory.* permissions.</summary>
public class InventoryTransactionPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(InventoryTransactionsController.Search), "Inventory.Transaction.Read")]
    [InlineData(nameof(InventoryTransactionsController.PostGoodsReceipt), "Inventory.Transaction.Create")]
    [InlineData(nameof(InventoryTransactionsController.GetStockBalance), "Inventory.Transaction.Read")]
    public void InventoryTransactionsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(InventoryTransactionsController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(InventoryTransactionsController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
