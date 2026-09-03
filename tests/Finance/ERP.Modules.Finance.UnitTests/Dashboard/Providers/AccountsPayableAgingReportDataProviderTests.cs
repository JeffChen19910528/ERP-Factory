using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetAccountsPayableAging;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class AccountsPayableAgingReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new AccountsPayableAgingReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.AccountsPayableAging");
        provider.DisplayName.Should().Be("Finance - Accounts Payable Aging");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new AccountsPayableAgingReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_UseCallersCompanyId_Not_AnyWidgetParameter()
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetAccountsPayableAgingQuery>(q => q.CompanyId == CompanyId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountsPayableAgingDto([new AccountsPayableAgingRowDto(Guid.NewGuid(), 50m, 0m, 0m, 0m, 0m, 50m)], 50m));

        var provider = new AccountsPayableAgingReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.AccountsPayable.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["companyId"] = Guid.NewGuid().ToString() });

        result.Rows.Should().HaveCount(2);
        sender.Verify(s => s.Send(It.Is<GetAccountsPayableAgingQuery>(q => q.CompanyId == CompanyId), It.IsAny<CancellationToken>()), Times.Once);
    }
}
