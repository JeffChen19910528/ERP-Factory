using ERP.Modules.Finance.Application.Dashboard.Dtos;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetBankBalanceSummary;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class BankBalanceReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new BankBalanceReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.BankBalance");
        provider.DisplayName.Should().Be("Finance - Bank Balance");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new BankBalanceReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnAccountRowsPlusTotalRow_When_PermissionGranted()
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.IsAny<GetBankBalanceSummaryQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new BankBalanceSummaryDto([new BankAccountBalanceLineDto(Guid.NewGuid(), "BANK-01", "Main Bank", 5000m)], 5000m));

        var provider = new BankBalanceReportDataProvider(sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.BankAccount.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        result.Rows.Should().HaveCount(2);
        result.Rows.Should().ContainSingle(r => (bool)r["IsTotalRow"]! && (decimal)r["CurrentBalance"]! == 5000m);
    }
}
