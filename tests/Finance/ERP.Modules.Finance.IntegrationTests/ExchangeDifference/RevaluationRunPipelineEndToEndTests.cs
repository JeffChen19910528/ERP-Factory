using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.ExchangeDifference.Commands.CreateRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Commands.ReverseRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Commands.SubmitRevaluationRun;
using ERP.Modules.Finance.Application.ExchangeDifference.Dtos;
using ERP.Modules.Finance.Domain.ExchangeDifference;
using FluentAssertions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using VoucherStatus = global::ERP.Modules.Finance.Domain.Vouchers.VoucherStatus;

namespace ERP.Modules.Finance.IntegrationTests.ExchangeDifference;

/// <summary>
/// True end-to-end proof of the Revaluation Run pipeline against a real MediatR container and real
/// SQLite-backed repositories: Preview persists nothing; Create -> Submit -> Workflow announces Approved
/// (final) -> exactly one Voucher created/Posted and the Run/Result marked Posted; Rejection posts nothing
/// (docs/specifications/usecases/finance/ExchangeDifferenceManagement.md, Acceptance Criteria 2-6, 9).
/// </summary>
public class RevaluationRunPipelineEndToEndTests : ExchangeDifferenceIntegrationTestBase
{
    private const string TargetModule = "Finance.RevaluationRun";

    private static IReadOnlyList<RevaluationSettlementRequest> NoSettlements => [];

    [Fact]
    public async Task Preview_Should_PersistNothing()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var preview = await sender.Send(new ERP.Modules.Finance.Application.ExchangeDifference.Queries.PreviewRevaluationRun.PreviewRevaluationRunQuery(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements));

        preview.Lines.Should().ContainSingle();
        preview.Lines[0].Outcome.Should().Be(nameof(RevaluationResultOutcome.Eligible));
        preview.Lines[0].ExchangeDifferenceAmount.Should().Be(100m); // 1000 * (1.20 - 1.10)

        var runRepository = scope.ServiceProvider.GetRequiredService<IRevaluationRunRepository>();
        (await runRepository.ExistsWithNumberInCompanyAsync(CompanyId, "FXR-2026-000001")).Should().BeFalse();
    }

    [Fact]
    public async Task FullPipeline_Should_CreateExactlyOneVoucher_And_MarkRunAndResultPosted()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);

        var runId = await sender.Send(new CreateRevaluationRunCommand(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements, fixture.ExchangeGainAccountId, fixture.ExchangeLossAccountId));

        var runRepository = scope.ServiceProvider.GetRequiredService<IRevaluationRunRepository>();
        var draft = await runRepository.GetByIdAsync(runId);
        draft!.Status.Should().Be(RevaluationRunStatus.Draft);
        draft.Results.Should().ContainSingle();

        await sender.Send(new SubmitRevaluationRunCommand(runId));
        var submitted = await runRepository.GetByIdAsync(runId);
        submitted!.Status.Should().Be(RevaluationRunStatus.PendingApproval);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await runRepository.GetByIdAsync(runId);
        posted!.Status.Should().Be(RevaluationRunStatus.Posted);
        posted.VoucherId.Should().NotBeNull();
        posted.Results.Single().Outcome.Should().Be(RevaluationResultOutcome.Posted);
        posted.Results.Single().PostedIdempotencyKey.Should().NotBeNull();

        var dbContext = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Infrastructure.Persistence.FinanceDbContext>();
        var revaluationVoucherCount = await dbContext.Vouchers.Where(v => v.CompanyId == CompanyId && v.VoucherNumber.Contains("FXR-")).CountAsync();
        revaluationVoucherCount.Should().Be(1, "the whole Run posts exactly one consolidated Voucher (Business Rule 13)");

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(posted.VoucherId!.Value);
        voucher!.Status.Should().Be(VoucherStatus.Posted);
        voucher.Lines.Sum(l => l.DebitAmount).Should().Be(voucher.Lines.Sum(l => l.CreditAmount), "the Voucher must balance");
    }

    [Fact]
    public async Task Rejection_Should_PostNothing_And_LeavePeriodRevaluable()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);

        var runId = await sender.Send(new CreateRevaluationRunCommand(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements, fixture.ExchangeGainAccountId, fixture.ExchangeLossAccountId));
        await sender.Send(new SubmitRevaluationRunCommand(runId));

        var runRepository = scope.ServiceProvider.GetRequiredService<IRevaluationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: false, IsFinal: true, Reason: "Not this period"));

        var rejected = await runRepository.GetByIdAsync(runId);
        rejected!.Status.Should().Be(RevaluationRunStatus.Rejected);
        rejected.VoucherId.Should().BeNull();
        rejected.Results.Single().Outcome.Should().Be(RevaluationResultOutcome.Eligible, "a Rejection never touches any Result");

        var dbContext = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Infrastructure.Persistence.FinanceDbContext>();
        (await dbContext.Vouchers.AnyAsync(v => v.CompanyId == CompanyId && v.VoucherNumber.Contains("FXR-"))).Should().BeFalse(
            "a Rejection creates no Voucher (only the fixture's own seed Voucher for the opening foreign balance may exist)");
    }

    [Fact]
    public async Task Reverse_Should_CreateNewReversingVoucher_And_ClearIdempotencyKey()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var fixture = await SetupAsync(sender);

        var runId = await sender.Send(new CreateRevaluationRunCommand(
            ExchangeDifferenceType.Unrealized, fixture.FirstPeriodId, RevaluationDate, RevaluationScopeType.AllForeignCurrencyAccounts, null, [],
            NoSettlements, fixture.ExchangeGainAccountId, fixture.ExchangeLossAccountId));
        await sender.Send(new SubmitRevaluationRunCommand(runId));

        var runRepository = scope.ServiceProvider.GetRequiredService<IRevaluationRunRepository>();
        var submitted = await runRepository.GetByIdAsync(runId);
        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, runId.ToString(), IsApproved: true, IsFinal: true, Reason: null));

        var posted = await runRepository.GetByIdAsync(runId);
        var originalVoucherId = posted!.VoucherId!.Value;

        await sender.Send(new ReverseRevaluationRunCommand(runId, "Incorrect scope selected", RevaluationDate));

        var reversed = await runRepository.GetByIdAsync(runId);
        reversed!.Status.Should().Be(RevaluationRunStatus.Reversed);
        reversed.ReversalVoucherId.Should().NotBeNull().And.NotBe(originalVoucherId);
        reversed.Results.Single().Outcome.Should().Be(RevaluationResultOutcome.Posted, "Business Rule 12 - the history row is preserved verbatim");
        reversed.Results.Single().PostedIdempotencyKey.Should().BeNull("the Reversal releases the claim so the period becomes revaluable again");

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var originalVoucher = await voucherRepository.GetByIdAsync(originalVoucherId);
        originalVoucher.Should().NotBeNull("the original Voucher is never deleted");
    }
}
