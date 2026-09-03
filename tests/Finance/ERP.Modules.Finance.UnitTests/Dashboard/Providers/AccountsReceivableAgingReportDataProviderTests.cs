using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.GetAccountsReceivableAging;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class AccountsReceivableAgingReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new AccountsReceivableAgingReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.AccountsReceivableAging");
        provider.DisplayName.Should().Be("Finance - Accounts Receivable Aging");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new AccountsReceivableAgingReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_UseCallersCompanyId_Not_AnyWidgetParameter()
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetAccountsReceivableAgingQuery>(q => q.CompanyId == CompanyId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AccountsReceivableAgingDto([new AccountsReceivableAgingRowDto(Guid.NewGuid(), 100m, 0m, 0m, 0m, 0m, 100m)], 100m));

        var provider = new AccountsReceivableAgingReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.AccountsReceivable.Read"]));

        // A malicious/unrelated companyId-shaped parameter must be ignored entirely - GetSchemaAsync never
        // declares a companyId parameter, and GetDataAsync never reads one.
        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["companyId"] = Guid.NewGuid().ToString() });

        result.Rows.Should().HaveCount(2);
        sender.Verify(s => s.Send(It.Is<GetAccountsReceivableAgingQuery>(q => q.CompanyId == CompanyId), It.IsAny<CancellationToken>()), Times.Once);
    }
}
