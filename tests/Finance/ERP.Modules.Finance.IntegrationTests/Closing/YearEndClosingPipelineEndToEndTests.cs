using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Closing.Commands.CreatePeriodClosing;
using ERP.Modules.Finance.Application.Closing.Commands.CreateYearEndClosing;
using ERP.Modules.Finance.Application.Closing.Commands.SubmitPeriodClosing;
using ERP.Modules.Finance.Application.Closing.Commands.SubmitYearEndClosing;
using ERP.Modules.Finance.Domain.Closing;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using FiscalPeriodStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalPeriodStatus;
using FiscalYearStatus = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYearStatus;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IPeriodClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IPeriodClosingRepository;
using IYearEndClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>
/// Real MediatR pipeline for Year-End Closing - every Period closed via its own Executed PeriodClose first
/// (Year-End Closing's own single derived checklist), then YearClose reaches Executed and FiscalYear.Status
/// Closed; then YearReopen reaches Executed and FiscalYear.Status returns to Open while EVERY Period remains
/// Closed (Business Rule 7 / Acceptance Criterion 7, docs/specifications/usecases/finance/FinancialClosing.md).
/// </summary>
public sealed class YearEndClosingPipelineEndToEndTests : ClosingIntegrationTestBase
{
    private const string PeriodTargetModule = "Finance.PeriodClosing";
    private const string YearTargetModule = "Finance.YearEndClosing";

    private static async Task CloseAllPeriodsAsync(ISender sender, IPublisher publisher, IPeriodClosingRepository periodClosingRepository, Guid fiscalYearId, IFiscalYearRepository fiscalYearRepository)
    {
        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fiscalYearId);
        foreach (var period in fiscalYear!.Periods.OrderBy(p => p.PeriodNumber).ToList())
        {
            var closingId = await sender.Send(new CreatePeriodClosingCommand(period.Id, ClosingType.PeriodClose, "Month-end close"));
            await sender.Send(new SubmitPeriodClosingCommand(closingId, null, ClosingType.PeriodClose));
            var submitted = await periodClosingRepository.GetByIdAsync(closingId);
            await publisher.Publish(new ApprovalOutcomeAnnounced(
                submitted!.WorkflowInstanceId!.Value, PeriodTargetModule, closingId.ToString(), IsApproved: true, IsFinal: true, Reason: null));
        }
    }

    [Fact]
    public async Task YearClose_Should_Reach_Executed_And_CloseFiscalYear_After_EveryPeriodExecutedPeriodClose()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var periodClosingRepository = scope.ServiceProvider.GetRequiredService<IPeriodClosingRepository>();
        var yearEndClosingRepository = scope.ServiceProvider.GetRequiredService<IYearEndClosingRepository>();
        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();
        var fixture = await SetupAsync(sender);

        await CloseAllPeriodsAsync(sender, publisher, periodClosingRepository, fixture.FiscalYearId, fiscalYearRepository);

        var yearClosingId = await sender.Send(new CreateYearEndClosingCommand(fixture.FiscalYearId, ClosingType.YearClose, "Year-end close"));
        await sender.Send(new SubmitYearEndClosingCommand(yearClosingId, ClosingType.YearClose));
        var submitted = await yearEndClosingRepository.GetByIdAsync(yearClosingId);
        submitted!.Status.Should().Be(ClosingStatus.PendingApproval);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, YearTargetModule, yearClosingId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var executed = await yearEndClosingRepository.GetByIdAsync(yearClosingId);
        executed!.Status.Should().Be(ClosingStatus.Executed);

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fixture.FiscalYearId);
        fiscalYear!.Status.Should().Be(FiscalYearStatus.Closed);
        fiscalYear.Periods.Should().OnlyContain(p => p.Status == FiscalPeriodStatus.Closed);
    }

    [Fact]
    public async Task YearReopen_Should_Reach_Executed_And_ReopenFiscalYear_While_EveryPeriod_RemainsClosed()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var periodClosingRepository = scope.ServiceProvider.GetRequiredService<IPeriodClosingRepository>();
        var yearEndClosingRepository = scope.ServiceProvider.GetRequiredService<IYearEndClosingRepository>();
        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();
        var fixture = await SetupAsync(sender);

        await CloseAllPeriodsAsync(sender, publisher, periodClosingRepository, fixture.FiscalYearId, fiscalYearRepository);

        var yearClosingId = await sender.Send(new CreateYearEndClosingCommand(fixture.FiscalYearId, ClosingType.YearClose, "Year-end close"));
        await sender.Send(new SubmitYearEndClosingCommand(yearClosingId, ClosingType.YearClose));
        var yearClosingSubmitted = await yearEndClosingRepository.GetByIdAsync(yearClosingId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            yearClosingSubmitted!.WorkflowInstanceId!.Value, YearTargetModule, yearClosingId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        (await fiscalYearRepository.GetByIdAsync(fixture.FiscalYearId))!.Status.Should().Be(FiscalYearStatus.Closed);

        var reopenId = await sender.Send(new CreateYearEndClosingCommand(fixture.FiscalYearId, ClosingType.YearReopen, "Correction needed"));
        reopenId.Should().NotBe(yearClosingId);
        await sender.Send(new SubmitYearEndClosingCommand(reopenId, ClosingType.YearReopen));
        var reopenSubmitted = await yearEndClosingRepository.GetByIdAsync(reopenId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            reopenSubmitted!.WorkflowInstanceId!.Value, YearTargetModule, reopenId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var reopenExecuted = await yearEndClosingRepository.GetByIdAsync(reopenId);
        reopenExecuted!.Status.Should().Be(ClosingStatus.Executed);

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(fixture.FiscalYearId);
        fiscalYear!.Status.Should().Be(FiscalYearStatus.Open);
        fiscalYear.Periods.Should().OnlyContain(
            p => p.Status == FiscalPeriodStatus.Closed,
            "Business Rule 7 / Acceptance Criterion 7: ReopenYear must never reopen the Year's own Periods.");
    }

    [Fact]
    public async Task YearEndClosing_Should_Throw_YEAR_END_CLOSING_ALREADY_PENDING_When_AnotherAttemptAlreadyPending()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var periodClosingRepository = scope.ServiceProvider.GetRequiredService<IPeriodClosingRepository>();
        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();
        var fixture = await SetupAsync(sender);
        await CloseAllPeriodsAsync(sender, publisher, periodClosingRepository, fixture.FiscalYearId, fiscalYearRepository);

        var firstId = await sender.Send(new CreateYearEndClosingCommand(fixture.FiscalYearId, ClosingType.YearClose, "Attempt 1"));
        await sender.Send(new SubmitYearEndClosingCommand(firstId, ClosingType.YearClose));

        var secondId = await sender.Send(new CreateYearEndClosingCommand(fixture.FiscalYearId, ClosingType.YearClose, "Attempt 2"));
        var act = async () => await sender.Send(new SubmitYearEndClosingCommand(secondId, ClosingType.YearClose));

        var exception = await act.Should().ThrowAsync<ERP.SharedKernel.Exceptions.BusinessRuleViolationException>();
        exception.Which.ErrorCode.Should().Be("YEAR_END_CLOSING_ALREADY_PENDING");
    }
}
