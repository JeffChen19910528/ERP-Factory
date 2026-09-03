using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalRegister;
using ERP.Modules.Finance.Application.Reports.Providers;
using ERP.Modules.Finance.UnitTests.Dashboard;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Reports.Providers;

public sealed class JournalRegisterReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new JournalRegisterReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.JournalRegister");
        provider.DisplayName.Should().Be("Finance - Journal Register");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new JournalRegisterReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = Guid.NewGuid().ToString() });

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_ReturnRowsPlusOneTotalRow_When_PermissionGranted()
    {
        var fiscalPeriodId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<GetJournalRegisterQuery>(q => q.FiscalPeriodId == fiscalPeriodId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new JournalRegisterDto(
                [new JournalRegisterRowDto(Guid.NewGuid(), fiscalPeriodId, new DateOnly(2026, 2, 1), "Entry", "General", "Posted", 100m, 100m)],
                100m, 100m, 1));

        var provider = new JournalRegisterReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.JournalEntry.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string> { ["fiscalPeriodId"] = fiscalPeriodId.ToString() });

        result.Rows.Should().HaveCount(2); // 1 entry row + 1 total row.
        result.Rows.Count(r => (bool)r["IsTotalRow"]!).Should().Be(1);
    }
}
