using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Infrastructure.Services;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace ERP.Modules.Sales.IntegrationTests;

public class DefaultApprovalChainResolverTests
{
    private static IConfiguration EmptyConfiguration() => new ConfigurationBuilder().Build();

    [Fact]
    public void Resolve_Should_UseDefaultTiers_When_Unconfigured()
    {
        var resolver = new DefaultApprovalChainResolver(EmptyConfiguration());

        var steps = resolver.Resolve(new ApprovalChainContext(Guid.NewGuid(), null, 25000m, "Standard"));

        steps.Should().Contain(s => s.ApproverRole == "SalesManager" && s.Level == 1);
        steps.Should().Contain(s => s.ApproverRole == "Finance" && s.Level == 2);
        steps.Should().NotContain(s => s.ApproverRole == "CFO");
    }

    [Fact]
    public void Resolve_Should_RequireOnlySalesManager_ForSmallOrders()
    {
        var resolver = new DefaultApprovalChainResolver(EmptyConfiguration());

        var steps = resolver.Resolve(new ApprovalChainContext(Guid.NewGuid(), null, 100m, "Standard"));

        steps.Should().ContainSingle();
        steps.Single().ApproverRole.Should().Be("SalesManager");
    }

    [Fact]
    public void Resolve_Should_AddDepartmentStep_When_DepartmentIdPresent()
    {
        var resolver = new DefaultApprovalChainResolver(EmptyConfiguration());

        var steps = resolver.Resolve(new ApprovalChainContext(Guid.NewGuid(), Guid.NewGuid(), 100m, "Standard"));

        steps.Should().Contain(s => s.ApproverRole == "DepartmentManager");
    }

    [Fact]
    public void Resolve_Should_NotAddDepartmentStep_When_NoDepartmentId()
    {
        var resolver = new DefaultApprovalChainResolver(EmptyConfiguration());

        var steps = resolver.Resolve(new ApprovalChainContext(Guid.NewGuid(), null, 100m, "Standard"));

        steps.Should().NotContain(s => s.ApproverRole == "DepartmentManager");
    }

    [Fact]
    public void Resolve_Should_GroupDepartmentAndCompanySteps_AtSameLevel_WhenBothEnabled()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Sales:Approval:CompanyApprovalEnabled"] = "true" })
            .Build();
        var resolver = new DefaultApprovalChainResolver(configuration);

        var steps = resolver.Resolve(new ApprovalChainContext(Guid.NewGuid(), Guid.NewGuid(), 100m, "Standard"));

        var departmentLevel = steps.Single(s => s.ApproverRole == "DepartmentManager").Level;
        var companyLevel = steps.Single(s => s.ApproverRole == "CompanyManager").Level;
        departmentLevel.Should().Be(companyLevel);
    }
}
