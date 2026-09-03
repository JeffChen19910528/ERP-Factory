using System.Reflection;
using ERP.Modules.Finance.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;

namespace ERP.Modules.Finance.IntegrationTests.Vouchers;

/// <summary>Mirrors GeneralLedgerPermissionTests exactly - verifies (via reflection over controller actions)
/// that every Voucher endpoint is gated by an explicit Finance.Voucher.* permission policy (4 total, per
/// docs/specifications/usecases/finance/Voucher.md's Permission Matrix - Approve/Reject are gated by
/// Workflow's own pre-existing policies, not a Finance-specific one).</summary>
public class VoucherPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(VouchersController.Search), "Finance.Voucher.Read")]
    [InlineData(nameof(VouchersController.GetById), "Finance.Voucher.Read")]
    [InlineData(nameof(VouchersController.Create), "Finance.Voucher.Create")]
    [InlineData(nameof(VouchersController.Submit), "Finance.Voucher.Submit")]
    [InlineData(nameof(VouchersController.Reverse), "Finance.Voucher.Reverse")]
    public void VouchersController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(VouchersController), action).Should().Be(expectedPolicy);

    [Fact]
    public void AllControllerActions_Should_HaveExplicitAuthorizePolicy()
    {
        var controllerActionMethods = typeof(VouchersController)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => !m.IsSpecialName);

        foreach (var method in controllerActionMethods)
        {
            method.GetCustomAttribute<AuthorizeAttribute>()?.Policy.Should().NotBeNullOrEmpty(
                $"{method.DeclaringType!.Name}.{method.Name} must be gated by an explicit permission policy.");
        }
    }
}
