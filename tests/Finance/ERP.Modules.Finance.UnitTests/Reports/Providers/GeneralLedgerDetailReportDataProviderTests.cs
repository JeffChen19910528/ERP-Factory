using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetGeneralLedgerDetail;
using ERP.Modules.Finance.Application.Reports.Providers;
using ERP.Modules.Finance.UnitTests.Dashboard;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Reports.Providers;

public sealed class GeneralLedgerDetailReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new GeneralLedgerDetailReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.GeneralLedgerDetail");
        provider.DisplayName.Should().Be("Finance - General Ledger Detail");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new GeneralLedgerDetailReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(
            Guid.NewGuid(), new Dictionary<string, string> { ["accountId"] = Guid.NewGuid().ToString(), ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_AccountIdParameterMissing()
    {
        var provider = new GeneralLedgerDetailReportDataProvider(
            Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.JournalEntry.Read"]));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnRows_When_PermissionGranted()
    {
        var accountId = Guid.NewGuid();
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetGeneralLedgerDetailQuery>(q => q.AccountId == accountId && q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new GeneralLedgerDetailDto(
                accountId, "1000", "Cash", fiscalPeriodId, 0m,
                [new GeneralLedgerDetailRowDto(Guid.NewGuid(), new DateOnly(2026, 2, 1), "General", "Line", 100m, 0m, 100m)], 100m));

        var provider = new GeneralLedgerDetailReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.JournalEntry.Read"]));

        var result = await provider.GetDataAsync(
            Guid.NewGuid(), new Dictionary<string, string> { ["accountId"] = accountId.ToString(), ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().ContainSingle();
        result.Rows[0]["RunningBalance"].Should().Be(100m);
    }
}
