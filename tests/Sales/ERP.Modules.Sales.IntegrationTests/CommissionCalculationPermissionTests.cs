using System.Reflection;
using ERP.Modules.Sales.Api.Controllers;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

public class CommissionCalculationPermissionTests
{
    private static string? PolicyOf(Type controllerType, string methodName)
    {
        var method = controllerType.GetMethod(methodName, BindingFlags.Public | BindingFlags.Instance)
            ?? throw new InvalidOperationException($"Method '{methodName}' not found on {controllerType.Name}.");

        return method.GetCustomAttribute<AuthorizeAttribute>()?.Policy;
    }

    [Theory]
    [InlineData(nameof(CommissionCalculationsController.Search), "Sales.CommissionCalculation.Read")]
    [InlineData(nameof(CommissionCalculationsController.GetById), "Sales.CommissionCalculation.Read")]
    [InlineData(nameof(CommissionCalculationsController.Approve), "Sales.CommissionCalculation.Approve")]
    [InlineData(nameof(CommissionCalculationsController.Reject), "Sales.CommissionCalculation.Reject")]
    [InlineData(nameof(CommissionCalculationsController.Settle), "Sales.CommissionCalculation.Settle")]
    [InlineData(nameof(CommissionCalculationsController.Void), "Sales.CommissionCalculation.Void")]
    public void CommissionCalculationsController_Actions_Require_ExpectedPolicy(string action, string expectedPolicy) =>
        PolicyOf(typeof(CommissionCalculationsController), action).Should().Be(expectedPolicy);
}
