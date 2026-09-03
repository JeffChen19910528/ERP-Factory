using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Dashboard.Queries.GetTaxPositionSummary;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.Modules.Finance.Application.TaxPosting.Queries.GetTaxSettlementStatus;
using ERP.Modules.Finance.Application.TaxPosting.Queries.SearchTaxAccountMappings;
using FluentAssertions;
using MediatR;
using Moq;

namespace ERP.Modules.Finance.UnitTests.Dashboard;

/// <summary>Exercises GetTaxPositionSummaryQueryHandler's own "every distinct Tax Profile the Company has an
/// Active TaxAccountMapping for, summed to Input/Output/Net Tax" roll-up. Both SearchTaxAccountMappingsQuery
/// and GetTaxSettlementStatusQuery are mocked - never reimplements Tax Settlement's own aggregation.</summary>
public sealed class GetTaxPositionSummaryQueryHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();

    private static TaxAccountMappingDto CreateMappingDto(Guid companyId, Guid taxProfileId, string direction) =>
        new(Guid.NewGuid(), companyId, taxProfileId, direction, Guid.NewGuid(), true, DateTimeOffset.UtcNow);

    [Fact]
    public async Task Handle_Should_ReturnZeroTotals_When_NoActiveTaxAccountMappings()
    {
        var companyId = Guid.NewGuid();
        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<SearchTaxAccountMappingsQuery>(q => q.CompanyId == companyId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<TaxAccountMappingDto>([], 1, 200, 0));

        var handler = new GetTaxPositionSummaryQueryHandler(sender.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetTaxPositionSummaryQuery(FiscalPeriodId), CancellationToken.None);

        result.Profiles.Should().BeEmpty();
        result.TotalInputTax.Should().Be(0m);
        result.TotalOutputTax.Should().Be(0m);
        result.TotalNetTax.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_ReturnSingleProfilePosition_When_OneTaxProfileHasASettlement()
    {
        var companyId = Guid.NewGuid();
        var taxProfileId = Guid.NewGuid();

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<SearchTaxAccountMappingsQuery>(q => q.CompanyId == companyId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<TaxAccountMappingDto>([CreateMappingDto(companyId, taxProfileId, "Input")], 1, 200, 1));
        sender.Setup(s => s.Send(new GetTaxSettlementStatusQuery(FiscalPeriodId, taxProfileId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaxSettlementStatusDto(true, Guid.NewGuid(), "Settled", 400m, 300m, -100m));

        var handler = new GetTaxPositionSummaryQueryHandler(sender.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetTaxPositionSummaryQuery(FiscalPeriodId), CancellationToken.None);

        result.Profiles.Should().ContainSingle();
        result.TotalInputTax.Should().Be(400m);
        result.TotalOutputTax.Should().Be(300m);
        result.TotalNetTax.Should().Be(-100m);
    }

    [Fact]
    public async Task Handle_Should_ExcludeProfile_When_NoSettlementExistsForThatPeriod()
    {
        var companyId = Guid.NewGuid();
        var taxProfileId = Guid.NewGuid();

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<SearchTaxAccountMappingsQuery>(q => q.CompanyId == companyId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<TaxAccountMappingDto>([CreateMappingDto(companyId, taxProfileId, "Output")], 1, 200, 1));
        sender.Setup(s => s.Send(new GetTaxSettlementStatusQuery(FiscalPeriodId, taxProfileId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaxSettlementStatusDto(false, null, null, null, null, null));

        var handler = new GetTaxPositionSummaryQueryHandler(sender.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetTaxPositionSummaryQuery(FiscalPeriodId), CancellationToken.None);

        result.Profiles.Should().BeEmpty();
        result.TotalInputTax.Should().Be(0m);
    }

    [Fact]
    public async Task Handle_Should_SumEveryDistinctTaxProfile_When_MultipleMappingsShareOneProfile()
    {
        var companyId = Guid.NewGuid();
        var taxProfile1 = Guid.NewGuid();
        var taxProfile2 = Guid.NewGuid();

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<SearchTaxAccountMappingsQuery>(q => q.CompanyId == companyId), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<TaxAccountMappingDto>(
                [CreateMappingDto(companyId, taxProfile1, "Input"), CreateMappingDto(companyId, taxProfile1, "Output"), CreateMappingDto(companyId, taxProfile2, "Input")],
                1, 200, 3));

        sender.Setup(s => s.Send(new GetTaxSettlementStatusQuery(FiscalPeriodId, taxProfile1), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaxSettlementStatusDto(true, Guid.NewGuid(), "Settled", 100m, 150m, 50m));
        sender.Setup(s => s.Send(new GetTaxSettlementStatusQuery(FiscalPeriodId, taxProfile2), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaxSettlementStatusDto(true, Guid.NewGuid(), "Settled", 20m, 5m, -15m));

        var handler = new GetTaxPositionSummaryQueryHandler(sender.Object, new FakeCurrentUserContext(TenantId, companyId, Guid.NewGuid()));

        var result = await handler.Handle(new GetTaxPositionSummaryQuery(FiscalPeriodId), CancellationToken.None);

        // Two distinct Tax Profiles even though there are three mappings (Input+Output share Profile 1).
        result.Profiles.Should().HaveCount(2);
        result.TotalInputTax.Should().Be(120m);
        result.TotalOutputTax.Should().Be(155m);
        result.TotalNetTax.Should().Be(35m);
    }

    [Fact]
    public async Task Handle_Should_ScopeByCallersCompanyId_Not_AnyOtherCompany()
    {
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var taxProfileA = Guid.NewGuid();
        var taxProfileB = Guid.NewGuid();

        var sender = new Mock<ISender>();
        sender.Setup(s => s.Send(It.Is<SearchTaxAccountMappingsQuery>(q => q.CompanyId == companyA), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<TaxAccountMappingDto>([CreateMappingDto(companyA, taxProfileA, "Input")], 1, 200, 1));
        sender.Setup(s => s.Send(It.Is<SearchTaxAccountMappingsQuery>(q => q.CompanyId == companyB), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new PagedResult<TaxAccountMappingDto>([CreateMappingDto(companyB, taxProfileB, "Input")], 1, 200, 1));
        sender.Setup(s => s.Send(new GetTaxSettlementStatusQuery(FiscalPeriodId, taxProfileA), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaxSettlementStatusDto(true, Guid.NewGuid(), "Settled", 10m, 10m, 0m));
        sender.Setup(s => s.Send(new GetTaxSettlementStatusQuery(FiscalPeriodId, taxProfileB), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new TaxSettlementStatusDto(true, Guid.NewGuid(), "Settled", 9999m, 9999m, 0m));

        var handlerForCompanyA = new GetTaxPositionSummaryQueryHandler(sender.Object, new FakeCurrentUserContext(TenantId, companyA, Guid.NewGuid()));
        var handlerForCompanyB = new GetTaxPositionSummaryQueryHandler(sender.Object, new FakeCurrentUserContext(TenantId, companyB, Guid.NewGuid()));

        var resultA = await handlerForCompanyA.Handle(new GetTaxPositionSummaryQuery(FiscalPeriodId), CancellationToken.None);
        var resultB = await handlerForCompanyB.Handle(new GetTaxPositionSummaryQuery(FiscalPeriodId), CancellationToken.None);

        resultA.TotalInputTax.Should().Be(10m);
        resultB.TotalInputTax.Should().Be(9999m);
    }
}
