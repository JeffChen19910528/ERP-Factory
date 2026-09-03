using ERP.BuildingBlocks.Application.Workflow;
using ERP.Modules.Finance.Application.Budget.Commands.AddBudgetLine;
using ERP.Modules.Finance.Application.Budget.Commands.AllocateLines;
using ERP.Modules.Finance.Application.Budget.Commands.CreateBudgetDefinition;
using ERP.Modules.Finance.Application.Budget.Commands.CreateBudgetRevision;
using ERP.Modules.Finance.Application.Budget.Commands.FreezeBudgetVersion;
using ERP.Modules.Finance.Application.Budget.Commands.SubmitBudgetDefinition;
using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Budget.Queries.GetBudgetDefinitionById;
using ERP.Modules.Finance.Domain.Budget;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;

namespace ERP.Modules.Finance.IntegrationTests.Budget;

/// <summary>
/// True end-to-end proof of the Budget Management pipeline against a real MediatR container and real
/// SQLite-backed repositories: Create -> AddLine/AllocateLines -> Submit -> Workflow announces the outcome ->
/// Approved/Rejected -> Freeze -> Revise, plus the negative paths every Edge Case in
/// docs/specifications/usecases/finance/BudgetManagement.md calls for.
/// </summary>
public class BudgetPipelineEndToEndTests : BudgetIntegrationTestBase
{
    private const string TargetModule = "Finance.Budget";

    private static BudgetLineRequest LineFor(BudgetFixture fixture, decimal amount = 1000m) =>
        new(fixture.ExpenseAccountId, fixture.FirstPeriodId, null, null, null, null, amount, BudgetCategory.OperatingExpense);

    private async Task<Guid> CreateWithLineAsync(ISender sender, BudgetFixture fixture, string name = "FY2026 Operating Budget")
    {
        var definitionId = await sender.Send(new CreateBudgetDefinitionCommand(name, fixture.FiscalYearId, BudgetScenario.Baseline, null));
        await sender.Send(new AddBudgetLineCommand(definitionId, LineFor(fixture)));
        return definitionId;
    }

    private static async Task AnnounceAsync(IPublisher publisher, Guid workflowInstanceId, Guid definitionId, bool isApproved, string? reason)
        => await publisher.Publish(new ApprovalOutcomeAnnounced(
            workflowInstanceId, TargetModule, definitionId.ToString(), isApproved, IsFinal: true, reason));

    [Fact]
    public async Task Create_Should_ProduceDraftVersionOne_WithZeroLines()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var definitionId = await sender.Send(
            new CreateBudgetDefinitionCommand("FY2026 Operating Budget", fixture.FiscalYearId, BudgetScenario.Baseline, "Planning"));

        var dto = await sender.Send(new GetBudgetDefinitionByIdQuery(definitionId));

        dto.Status.Should().Be(nameof(BudgetDefinitionStatus.Draft));
        dto.Scenario.Should().Be(nameof(BudgetScenario.Baseline));
        dto.CurrentVersionNumber.Should().Be(1);
        dto.Versions.Single().Lines.Should().BeEmpty();
    }

    [Fact]
    public async Task FullPipeline_Should_SubmitAndApprove_When_WorkflowApprovesFinal()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var repository = scope.ServiceProvider.GetRequiredService<IBudgetDefinitionRepository>();
        var fixture = await SetupAsync(sender);

        var definitionId = await CreateWithLineAsync(sender, fixture);
        await sender.Send(new SubmitBudgetDefinitionCommand(definitionId));

        var submitted = await repository.GetByIdAsync(definitionId);
        submitted!.Status.Should().Be(BudgetDefinitionStatus.PendingApproval);
        submitted.CurrentVersion.Status.Should().Be(BudgetVersionStatus.PendingApproval);
        submitted.WorkflowInstanceId.Should().NotBeNull();

        await AnnounceAsync(publisher, submitted.WorkflowInstanceId!.Value, definitionId, isApproved: true, reason: null);

        var approved = await repository.GetByIdAsync(definitionId);
        approved!.Status.Should().Be(BudgetDefinitionStatus.Approved);
        approved.CurrentVersion.Status.Should().Be(BudgetVersionStatus.Approved);
    }

    [Fact]
    public async Task FullPipeline_Should_Reject_And_RecordReason_When_WorkflowRejects()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var repository = scope.ServiceProvider.GetRequiredService<IBudgetDefinitionRepository>();
        var fixture = await SetupAsync(sender);

        var definitionId = await CreateWithLineAsync(sender, fixture);
        await sender.Send(new SubmitBudgetDefinitionCommand(definitionId));

        var submitted = await repository.GetByIdAsync(definitionId);
        await AnnounceAsync(publisher, submitted!.WorkflowInstanceId!.Value, definitionId, isApproved: false, reason: "Over the cap.");

        var rejected = await repository.GetByIdAsync(definitionId);
        rejected!.Status.Should().Be(BudgetDefinitionStatus.Rejected);
        rejected.CurrentVersion.Status.Should().Be(BudgetVersionStatus.Rejected);
        rejected.RejectionReason.Should().Be("Over the cap.");

        // A rejected Budget may open a fresh Draft Version to try again (Business Rule 6).
        var retryVersionId = await sender.Send(new CreateBudgetRevisionCommand(definitionId));
        var retrying = await repository.GetByIdAsync(definitionId);
        retrying!.CurrentVersion.Id.Should().Be(retryVersionId);
        retrying.CurrentVersion.Status.Should().Be(BudgetVersionStatus.Draft);
    }

    [Fact]
    public async Task NonFinalApproval_Should_LeaveDefinition_PendingApproval()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var repository = scope.ServiceProvider.GetRequiredService<IBudgetDefinitionRepository>();
        var fixture = await SetupAsync(sender);

        var definitionId = await CreateWithLineAsync(sender, fixture);
        await sender.Send(new SubmitBudgetDefinitionCommand(definitionId));
        var submitted = await repository.GetByIdAsync(definitionId);

        await publisher.Publish(new ApprovalOutcomeAnnounced(
            submitted!.WorkflowInstanceId!.Value, TargetModule, definitionId.ToString(), IsApproved: true, IsFinal: false, Reason: null));

        var stillPending = await repository.GetByIdAsync(definitionId);
        stillPending!.Status.Should().Be(BudgetDefinitionStatus.PendingApproval);
    }

    [Fact]
    public async Task Submit_Should_Fail_When_CurrentVersionHasNoLines()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var definitionId = await sender.Send(
            new CreateBudgetDefinitionCommand("FY2026 Empty", fixture.FiscalYearId, BudgetScenario.Baseline, null));

        var act = () => sender.Send(new SubmitBudgetDefinitionCommand(definitionId));

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "BUDGET_VERSION_HAS_NO_LINES");
    }

    [Fact]
    public async Task AddLine_Should_Fail_When_FiscalPeriodBelongsToAnotherFiscalYear()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var definitionId = await sender.Send(
            new CreateBudgetDefinitionCommand("FY2026 Wrong Period", fixture.FiscalYearId, BudgetScenario.Baseline, null));

        var foreignPeriodLine = new BudgetLineRequest(
            fixture.ExpenseAccountId, Guid.NewGuid(), null, null, null, null, 100m, BudgetCategory.Other);

        var act = () => sender.Send(new AddBudgetLineCommand(definitionId, foreignPeriodLine));

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "FISCAL_PERIOD_NOT_IN_FISCAL_YEAR");
    }

    [Fact]
    public async Task AddLine_Should_Fail_When_AccountDoesNotAllowPosting()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var definitionId = await sender.Send(
            new CreateBudgetDefinitionCommand("FY2026 Non Posting", fixture.FiscalYearId, BudgetScenario.Baseline, null));

        var line = new BudgetLineRequest(fixture.NonPostingAccountId, fixture.FirstPeriodId, null, null, null, null, 100m, BudgetCategory.Other);

        var act = () => sender.Send(new AddBudgetLineCommand(definitionId, line));

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "ACCOUNT_NOT_POSTING_ALLOWED");
    }

    [Fact]
    public async Task AllocateLines_Should_ReplaceTheWholeDraftLineSet()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var definitionId = await CreateWithLineAsync(sender, fixture, "FY2026 Allocation");

        await sender.Send(new AllocateLinesCommand(definitionId, [
            LineFor(fixture, 2000m),
            new BudgetLineRequest(fixture.RevenueAccountId, fixture.SecondPeriodId, null, "CC-9", "PRJ-9", null, 5000m, BudgetCategory.Revenue)
        ]));

        var dto = await sender.Send(new GetBudgetDefinitionByIdQuery(definitionId));

        dto.Versions.Single().Lines.Should().HaveCount(2);
        dto.CurrentVersionTotalAmount.Should().Be(7000m);
    }

    [Fact]
    public async Task Freeze_Should_Fail_When_VersionIsNotApproved()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var definitionId = await CreateWithLineAsync(sender, fixture, "FY2026 Freeze Guard");

        var act = () => sender.Send(new FreezeBudgetVersionCommand(definitionId));

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "BUDGET_VERSION_NOT_APPROVED");
    }

    [Fact]
    public async Task Freeze_Should_LockTheVersion_AgainstAnyFurtherLineChange()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var repository = scope.ServiceProvider.GetRequiredService<IBudgetDefinitionRepository>();
        var fixture = await SetupAsync(sender);

        var definitionId = await CreateWithLineAsync(sender, fixture, "FY2026 Frozen");
        await sender.Send(new SubmitBudgetDefinitionCommand(definitionId));
        var submitted = await repository.GetByIdAsync(definitionId);
        await AnnounceAsync(publisher, submitted!.WorkflowInstanceId!.Value, definitionId, isApproved: true, reason: null);

        await sender.Send(new FreezeBudgetVersionCommand(definitionId));

        var frozen = await repository.GetByIdAsync(definitionId);
        frozen!.Status.Should().Be(BudgetDefinitionStatus.Frozen);
        frozen.CurrentVersion.Status.Should().Be(BudgetVersionStatus.Frozen);

        var addAct = () => sender.Send(new AddBudgetLineCommand(definitionId, LineFor(fixture)));
        (await addAct.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "BUDGET_VERSION_IS_FROZEN");

        var allocateAct = () => sender.Send(new AllocateLinesCommand(definitionId, [LineFor(fixture)]));
        (await allocateAct.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "BUDGET_VERSION_IS_FROZEN");
    }

    [Fact]
    public async Task Revise_Should_Fail_When_VersionIsNotFrozen()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var definitionId = await CreateWithLineAsync(sender, fixture, "FY2026 Revise Guard");

        var act = () => sender.Send(new CreateBudgetRevisionCommand(definitionId));

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "BUDGET_VERSION_NOT_FROZEN");
    }

    [Fact]
    public async Task Revise_Should_SupersedeFrozenVersion_And_DeepCopyItsLines()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
        var repository = scope.ServiceProvider.GetRequiredService<IBudgetDefinitionRepository>();
        var fixture = await SetupAsync(sender);

        var definitionId = await CreateWithLineAsync(sender, fixture, "FY2026 Revision");
        await sender.Send(new SubmitBudgetDefinitionCommand(definitionId));
        var submitted = await repository.GetByIdAsync(definitionId);
        await AnnounceAsync(publisher, submitted!.WorkflowInstanceId!.Value, definitionId, isApproved: true, reason: null);
        await sender.Send(new FreezeBudgetVersionCommand(definitionId));

        var newVersionId = await sender.Send(new CreateBudgetRevisionCommand(definitionId));

        var revised = await repository.GetByIdAsync(definitionId);
        revised!.Status.Should().Be(BudgetDefinitionStatus.Revising);
        revised.Versions.Should().HaveCount(2);

        var superseded = revised.Versions.Single(v => v.VersionNumber == 1);
        superseded.Status.Should().Be(BudgetVersionStatus.Superseded);
        superseded.IsCurrent.Should().BeFalse();
        superseded.Lines.Should().HaveCount(1, "a superseded Version is retained forever, never deleted");

        var revision = revised.CurrentVersion;
        revision.Id.Should().Be(newVersionId);
        revision.VersionNumber.Should().Be(2);
        revision.Status.Should().Be(BudgetVersionStatus.Draft);
        revision.CreatedFromVersionId.Should().Be(superseded.Id);
        revision.Lines.Should().HaveCount(1);
        revision.Lines.Single().Id.Should().NotBe(superseded.Lines.Single().Id);

        // The revision is editable and re-submittable through the ordinary cycle again.
        await sender.Send(new AddBudgetLineCommand(definitionId, LineFor(fixture, 500m)));
        await sender.Send(new SubmitBudgetDefinitionCommand(definitionId));

        var resubmitted = await repository.GetByIdAsync(definitionId);
        resubmitted!.Status.Should().Be(BudgetDefinitionStatus.PendingApproval);
        resubmitted.CurrentVersion.Lines.Should().HaveCount(2);
    }
}
