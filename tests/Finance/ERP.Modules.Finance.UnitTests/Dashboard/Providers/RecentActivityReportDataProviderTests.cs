using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Dashboard.Providers;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Queries.SearchVouchers;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard.Providers;

public sealed class RecentActivityReportDataProviderTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();

    private static VoucherDto CreateVoucher(string number) =>
        new(Guid.NewGuid(), number, "Journal", Guid.NewGuid(), new DateOnly(2026, 3, 1), "Test Voucher", null, null, "Posted", null, null, null, 100m, 100m, []);

    [Fact]
    public void ProviderKey_And_DisplayName_Should_BeStable()
    {
        var provider = new RecentActivityReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid()));

        provider.ProviderKey.Should().Be("Finance.RecentActivity");
        provider.DisplayName.Should().Be("Finance - Recent Activity");
    }

    [Fact]
    public async Task GetDataAsync_Should_Throw_When_PermissionDenied()
    {
        var provider = new RecentActivityReportDataProvider(Mock.Of<ISender>(), new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), []));

        var act = () => provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task GetDataAsync_Should_QueryCallersCompanyId_With50PageSize_And_NoFilters()
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(
                It.Is<SearchVouchersQuery>(q => q.CompanyId == CompanyId && q.Parameters.PageSize == 50 && q.FiscalPeriodId == null && q.VoucherType == null && q.Status == null),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<VoucherDto>([CreateVoucher("V-0001")], 1, 50, 1));

        var provider = new RecentActivityReportDataProvider(
            sender.Object, new FakeCurrentUserContext(TenantId, CompanyId, Guid.NewGuid(), ["Finance.Voucher.Read"]));

        var result = await provider.GetDataAsync(Guid.NewGuid(), new Dictionary<string, string>());

        result.Rows.Should().ContainSingle();
        sender.Verify(s => s.Send(It.Is<SearchVouchersQuery>(q => q.CompanyId == CompanyId), It.IsAny<CancellationToken>()), Times.Once);
    }
}
