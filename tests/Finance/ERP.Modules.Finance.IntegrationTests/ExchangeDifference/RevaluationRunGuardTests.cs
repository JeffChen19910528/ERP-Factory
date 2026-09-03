using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.ExchangeDifference.Commands.CreateRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Commands.SubmitRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Application.ExchangeDifference.Queries.PreviewRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.Modules.Finance.Application.FiscalYears.Commands.CloseFiscalPeriod;
using ERP.Modules.Finance.Domain.ExchangeDifference;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;

namespace ERP.Modules.Finance.IntegrationTests.ExchangeDifference;

/// <summary>
/// Idempotency, closed-period, and company-isolation guard tests for the Revaluation Run pipeline
/// (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Acceptance Criteria 7, 8, 12).
/// </summary>
public class RevaluationRunGuardTests : ExchangeDifferenceIntegrationTestBase
{
    private const string TargetModule = "Finance.RevaluationRun";
    private static IReadOnlyList<RevaluationSettlementRequest> NoSettlements => [];

    [Fact]
    public async Task SecondRun_TargetingSameAlreadyPostedAccountAndPeriod_Should_BeSkipped_Not_DoublePosted()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);

        var runAId = await sender.Send(new CreateRevaluationRunCommand(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements, fixture.ExchangeGainAccountId, fixture.ExchangeLossAccountId));
        await sender.Send(new SubmitRevaluationRunCommand(runAId));

        var runRepository = scope.ServiceProvider.GetRequiredService<IRevaluationRunRepository>();
        var submittedA = await runRepository.GetByIdAsync(runAId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedA!.WorkflowInstanceId!.Value, TargetModule, runAId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var postedA = await runRepository.GetByIdAsync(runAId);
        postedA!.Status.Should().Be(RevaluationRunStatus.Posted);

        // A fresh Preview after Run A Posted must Skip the same Account/Period - the application-layer
        // pre-check that turns the common case into a clean Skipped line (Idempotency).
        var preview = await sender.Send(new PreviewRevaluationRunQuery(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements));

        preview.Lines.Should().ContainSingle();
        preview.Lines[0].Outcome.Should().Be(nameof(RevaluationResultOutcome.Skipped));
        preview.Lines[0].SkipReason.Should().Be("ACCOUNT_ALREADY_REVALUED_FOR_PERIOD");

        // Creating a second Run from that Preview persists a Skipped Result, not a second Eligible one - so
        // Submitting and Approving it can never create a second Voucher for the same Account/Period.
        var runBId = await sender.Send(new CreateRevaluationRunCommand(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements, fixture.ExchangeGainAccountId, fixture.ExchangeLossAccountId));
        await sender.Send(new SubmitRevaluationRunCommand(runBId));
        var submittedB = await runRepository.GetByIdAsync(runBId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submittedB!.WorkflowInstanceId!.Value, TargetModule, runBId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var postedB = await runRepository.GetByIdAsync(runBId);
        postedB!.Status.Should().Be(
            RevaluationRunStatus.Rejected, "Run B's only Result was already Skipped at Create, leaving nothing eligible to post");

        var dbContext = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Infrastructure.Persistence.FinanceDbContext>();
        var revaluationVoucherCount = dbContext.Vouchers.Count(v => v.CompanyId == CompanyId && v.VoucherNumber.Contains("FXR-"));
        revaluationVoucherCount.Should().Be(1, "the same Account/Period must never be revalued and posted twice");
    }

    [Fact]
    public async Task Create_Should_Throw_When_FiscalPeriodClosed()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(CompanyId, fixture.FirstPeriodId);
        await sender.Send(new CloseFiscalPeriodCommand(fiscalYear!.Id, fixture.FirstPeriodId));

        var act = async () => await sender.Send(new CreateRevaluationRunCommand(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements, fixture.ExchangeGainAccountId, fixture.ExchangeLossAccountId));

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "FISCAL_PERIOD_NOT_OPEN");
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_RunBelongsToAnotherCompany()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var runId = await sender.Send(new CreateRevaluationRunCommand(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements, fixture.ExchangeGainAccountId, fixture.ExchangeLossAccountId));

        var runRepository = scope.ServiceProvider.GetRequiredService<IRevaluationRunRepository>();
        var run = await runRepository.GetByIdAsync(runId);

        // Risk 7 / Business Rule 1: EnsureBelongsToCompany surfaces a mismatch as EntityNotFoundException, so
        // a caller in a different Company can never even learn the Run exists.
        var act = () => run!.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }
}
