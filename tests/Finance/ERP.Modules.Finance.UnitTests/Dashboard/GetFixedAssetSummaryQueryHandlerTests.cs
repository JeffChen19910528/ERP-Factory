using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetFixedAssetSummary;
using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using ERP.Modules.Finance.Application.FixedAssets.Queries.SearchFixedAssets;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard;

/// <summary>Exercises GetFixedAssetSummaryQueryHandler's own "every InService Fixed Asset, cost minus
/// accumulated depreciation" roll-up. SearchFixedAssetsQuery and IAccumulatedDepreciationQuery are both
/// mocked - never reimplements the depreciation calculation itself.</summary>
public sealed class GetFixedAssetSummaryQueryHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly DateOnly AsOfDate = new(2026, 9, 3);

    private static FixedAssetDto CreateDto(Guid id, string number, decimal capitalizedCostAsPosted) =>
        new(id, number, $"{number} Asset", Guid.NewGuid(), new DateOnly(2025, 1, 1), capitalizedCostAsPosted, 0m, capitalizedCostAsPosted,
            capitalizedCostAsPosted, null, null, null, null, null, null, null, "InService", null, null, null, null, null, null, null, null, null);

    private static Mock<ISender> BuildSenderWithAssets(Guid companyId, IReadOnlyCollection<FixedAssetDto> assets)
    {
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(
                It.Is<SearchFixedAssetsQuery>(q => q.CompanyId == companyId && q.Status == "InService"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<FixedAssetDto>(assets, 1, 200, assets.Count));
        return sender;
    }

    [Fact]
    public async Task Handle_Should_ReturnZeroTotals_When_NoActiveFixedAssets()
    {
        var companyId = Guid.NewGuid();
        var sender = BuildSenderWithAssets(companyId, []);
        var depreciationQuery = new Mock<IAccumulatedDepreciationQuery>();
        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());

        var handler = new GetFixedAssetSummaryQueryHandler(sender.Object, depreciationQuery.Object, currentUser);

        var result = await handler.Handle(new GetFixedAssetSummaryQuery(AsOfDate), CancellationToken.None);

        result.AssetCount.Should().Be(0);
        result.TotalCost.Should().Be(0m);
        result.TotalAccumulatedDepreciation.Should().Be(0m);
        result.TotalNetBookValue.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_ComputeNetBookValue_When_SingleFixedAsset()
    {
        var companyId = Guid.NewGuid();
        var asset = CreateDto(Guid.NewGuid(), "FA-01", 10000m);
        var sender = BuildSenderWithAssets(companyId, [asset]);

        var depreciationQuery = new Mock<IAccumulatedDepreciationQuery>();
        depreciationQuery.Setup(q => q.GetAsOfAsync(companyId, asset.Id, AsOfDate, It.IsAny<CancellationToken>())).ReturnsAsync(3000m);

        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());
        var handler = new GetFixedAssetSummaryQueryHandler(sender.Object, depreciationQuery.Object, currentUser);

        var result = await handler.Handle(new GetFixedAssetSummaryQuery(AsOfDate), CancellationToken.None);

        result.AssetCount.Should().Be(1);
        result.TotalCost.Should().Be(10000m);
        result.TotalAccumulatedDepreciation.Should().Be(3000m);
        result.TotalNetBookValue.Should().Be(7000m);
    }

    [Fact]
    public async Task Handle_Should_SumEveryAsset_When_MultipleFixedAssets()
    {
        var companyId = Guid.NewGuid();
        var asset1 = CreateDto(Guid.NewGuid(), "FA-01", 10000m);
        var asset2 = CreateDto(Guid.NewGuid(), "FA-02", 5000m);
        var sender = BuildSenderWithAssets(companyId, [asset1, asset2]);

        var depreciationQuery = new Mock<IAccumulatedDepreciationQuery>();
        depreciationQuery.Setup(q => q.GetAsOfAsync(companyId, asset1.Id, AsOfDate, It.IsAny<CancellationToken>())).ReturnsAsync(3000m);
        depreciationQuery.Setup(q => q.GetAsOfAsync(companyId, asset2.Id, AsOfDate, It.IsAny<CancellationToken>())).ReturnsAsync(1000m);

        var currentUser = new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid());
        var handler = new GetFixedAssetSummaryQueryHandler(sender.Object, depreciationQuery.Object, currentUser);

        var result = await handler.Handle(new GetFixedAssetSummaryQuery(AsOfDate), CancellationToken.None);

        result.AssetCount.Should().Be(2);
        result.TotalCost.Should().Be(15000m);
        result.TotalAccumulatedDepreciation.Should().Be(4000m);
        result.TotalNetBookValue.Should().Be(11000m);
    }

    [Fact]
    public async Task Handle_Should_ScopeByCallersCompanyId_Not_AnyOtherCompany()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var assetA = CreateDto(Guid.NewGuid(), "FA-A", 100m);
        var assetB = CreateDto(Guid.NewGuid(), "FA-B", 9999m);

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<SearchFixedAssetsQuery>(q => q.CompanyId == companyA), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<FixedAssetDto>([assetA], 1, 200, 1));
        sender.Setup(s => s.Send(It.Is<SearchFixedAssetsQuery>(q => q.CompanyId == companyB), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<FixedAssetDto>([assetB], 1, 200, 1));

        var depreciationQuery = new Mock<IAccumulatedDepreciationQuery>();
        depreciationQuery.Setup(q => q.GetAsOfAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), AsOfDate, It.IsAny<CancellationToken>())).ReturnsAsync(0m);

        var handlerForCompanyA = new GetFixedAssetSummaryQueryHandler(sender.Object, depreciationQuery.Object, new FakeCurrentUserContext(TenantId, companyA, Guid.NewGuid()));
        var handlerForCompanyB = new GetFixedAssetSummaryQueryHandler(sender.Object, depreciationQuery.Object, new FakeCurrentUserContext(TenantId, companyB, Guid.NewGuid()));

        var resultA = await handlerForCompanyA.Handle(new GetFixedAssetSummaryQuery(AsOfDate), CancellationToken.None);
        var resultB = await handlerForCompanyB.Handle(new GetFixedAssetSummaryQuery(AsOfDate), CancellationToken.None);

        resultA.TotalCost.Should().Be(100m);
        resultB.TotalCost.Should().Be(9999m);
    }
}
