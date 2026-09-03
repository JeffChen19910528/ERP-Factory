using ERP.Modules.Finance.Domain.Budget;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

/// <summary>Aggregate/Version/Line lifecycle for Budget Management, mirroring VoucherTests' own shape
/// (docs/specifications/usecases/finance/BudgetManagement.md).</summary>
public class BudgetDefinitionTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalYearId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid AccountId = Guid.NewGuid();

    private static BudgetLineInput Line(decimal amount = 100m, BudgetCategory category = BudgetCategory.Other) =>
        new(AccountId, FiscalPeriodId, null, null, null, null, amount, category);

    private static BudgetDefinition CreateDefinition(string name = "FY2026 Operating Budget") =>
        BudgetDefinition.Create(TenantId, CompanyId, name, FiscalYearId, BudgetScenario.Baseline, "Test", ActorId);

    private static BudgetDefinition ApprovedDefinition()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);
        definition.Submit(ActorId);
        definition.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
        definition.Approve(ActorId);
        return definition;
    }

    private static BudgetDefinition FrozenDefinition()
    {
        var definition = ApprovedDefinition();
        definition.FreezeCurrentVersion(ActorId);
        return definition;
    }

    [Fact]
    public void Create_Should_CreateVersionOne_AsDraft_WithZeroLines()
    {
        var definition = CreateDefinition();

        definition.Status.Should().Be(BudgetDefinitionStatus.Draft);
        definition.Versions.Should().HaveCount(1);
        definition.CurrentVersion.VersionNumber.Should().Be(1);
        definition.CurrentVersion.Status.Should().Be(BudgetVersionStatus.Draft);
        definition.CurrentVersion.IsCurrent.Should().BeTrue();
        definition.CurrentVersion.CreatedFromVersionId.Should().BeNull();
        definition.CurrentVersion.Lines.Should().BeEmpty();
    }

    [Fact]
    public void Create_Should_Throw_When_NameMissing()
    {
        var act = () => BudgetDefinition.Create(TenantId, CompanyId, "  ", FiscalYearId, BudgetScenario.Baseline, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BUDGET_DEFINITION_NAME_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalYearMissing()
    {
        var act = () => BudgetDefinition.Create(TenantId, CompanyId, "FY2026", Guid.Empty, BudgetScenario.Baseline, null, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BUDGET_DEFINITION_FISCAL_YEAR_REQUIRED");
    }

    [Fact]
    public void AddLine_Should_Throw_When_AmountNotPositive()
    {
        var definition = CreateDefinition();

        var act = () => definition.AddLine(Line(0m), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_LINE_AMOUNT_MUST_BE_POSITIVE");
    }

    [Fact]
    public void AddLine_Should_Throw_When_AmountNegative()
    {
        var definition = CreateDefinition();

        var act = () => definition.AddLine(Line(-50m), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_LINE_AMOUNT_MUST_BE_POSITIVE");
    }

    [Fact]
    public void AddLine_Should_DefaultCategory_ToOther()
    {
        var definition = CreateDefinition();

        definition.AddLine(new BudgetLineInput(AccountId, FiscalPeriodId, null, null, null, null, 100m), ActorId);

        definition.CurrentVersion.Lines.Single().Category.Should().Be(BudgetCategory.Other);
    }

    [Fact]
    public void AllocateLines_Should_ReplaceTheWholeDraftLineSet()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(100m), ActorId);

        definition.AllocateLines([Line(200m), Line(300m)], ActorId);

        definition.CurrentVersion.Lines.Should().HaveCount(2);
        definition.CurrentVersion.TotalAmount.Should().Be(500m);
    }

    [Fact]
    public void Submit_Should_Throw_When_VersionHasNoLines()
    {
        var definition = CreateDefinition();

        var act = () => definition.Submit(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_VERSION_HAS_NO_LINES");
    }

    [Fact]
    public void Submit_Should_MoveDefinitionAndVersion_ToPendingApproval()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);

        definition.Submit(ActorId);

        definition.Status.Should().Be(BudgetDefinitionStatus.PendingApproval);
        definition.CurrentVersion.Status.Should().Be(BudgetVersionStatus.PendingApproval);
    }

    [Fact]
    public void AttachWorkflowInstance_Should_Throw_When_NotPendingApproval()
    {
        var definition = CreateDefinition();

        var act = () => definition.AttachWorkflowInstance(Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_DEFINITION_INVALID_TRANSITION");
    }

    [Fact]
    public void Approve_Should_MoveDefinitionAndVersion_ToApproved()
    {
        var definition = ApprovedDefinition();

        definition.Status.Should().Be(BudgetDefinitionStatus.Approved);
        definition.CurrentVersion.Status.Should().Be(BudgetVersionStatus.Approved);
    }

    [Fact]
    public void Reject_Should_MoveBoth_ToRejected_And_RecordReason()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);
        definition.Submit(ActorId);

        definition.Reject("Over the departmental cap.", ActorId);

        definition.Status.Should().Be(BudgetDefinitionStatus.Rejected);
        definition.CurrentVersion.Status.Should().Be(BudgetVersionStatus.Rejected);
        definition.RejectionReason.Should().Be("Over the departmental cap.");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonMissing()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);
        definition.Submit(ActorId);

        var act = () => definition.Reject("  ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BUDGET_DEFINITION_REJECTION_REASON_REQUIRED");
    }

    [Fact]
    public void Freeze_Should_Throw_When_VersionNotApproved()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);

        var act = () => definition.FreezeCurrentVersion(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_VERSION_NOT_APPROVED");
    }

    [Fact]
    public void Freeze_Should_MoveBoth_ToFrozen()
    {
        var definition = FrozenDefinition();

        definition.Status.Should().Be(BudgetDefinitionStatus.Frozen);
        definition.CurrentVersion.Status.Should().Be(BudgetVersionStatus.Frozen);
    }

    [Fact]
    public void AddLine_Should_Throw_When_VersionIsFrozen()
    {
        var definition = FrozenDefinition();

        var act = () => definition.AddLine(Line(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_VERSION_IS_FROZEN");
    }

    [Fact]
    public void AllocateLines_Should_Throw_When_VersionIsFrozen()
    {
        var definition = FrozenDefinition();

        var act = () => definition.AllocateLines([Line()], ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_VERSION_IS_FROZEN");
    }

    [Fact]
    public void AddLine_Should_Throw_When_VersionIsPendingApproval()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);
        definition.Submit(ActorId);

        var act = () => definition.AddLine(Line(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_VERSION_NOT_DRAFT");
    }

    [Fact]
    public void CreateRevision_Should_Throw_When_VersionNotFrozen()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);

        var act = () => definition.CreateRevision(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_VERSION_NOT_FROZEN");
    }

    [Fact]
    public void CreateRevision_Should_Throw_When_VersionOnlyApproved()
    {
        var definition = ApprovedDefinition();

        var act = () => definition.CreateRevision(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BUDGET_VERSION_NOT_FROZEN");
    }

    [Fact]
    public void CreateRevision_Should_SupersedeSource_And_DeepCopyLines()
    {
        var definition = FrozenDefinition();
        var sourceVersion = definition.CurrentVersion;
        var sourceLineId = sourceVersion.Lines.Single().Id;

        var revision = definition.CreateRevision(ActorId);

        sourceVersion.Status.Should().Be(BudgetVersionStatus.Superseded);
        sourceVersion.IsCurrent.Should().BeFalse();
        sourceVersion.Lines.Should().HaveCount(1, "a superseded Version is retained forever, never emptied or deleted");

        revision.VersionNumber.Should().Be(2);
        revision.Status.Should().Be(BudgetVersionStatus.Draft);
        revision.IsCurrent.Should().BeTrue();
        revision.CreatedFromVersionId.Should().Be(sourceVersion.Id);
        revision.Lines.Should().HaveCount(1);
        revision.Lines.Single().Id.Should().NotBe(sourceLineId, "the revision's Lines are deep copies, not the same rows");
        revision.Lines.Single().Amount.Should().Be(100m);

        definition.CurrentVersion.Should().Be(revision);
        definition.Status.Should().Be(BudgetDefinitionStatus.Revising);
        definition.Versions.Should().HaveCount(2);
    }

    [Fact]
    public void CreateRevision_Should_BePermitted_FromRejectedVersion_ToRetry()
    {
        var definition = CreateDefinition();
        definition.AddLine(Line(), ActorId);
        definition.Submit(ActorId);
        definition.Reject("Try again.", ActorId);

        var revision = definition.CreateRevision(ActorId);

        revision.VersionNumber.Should().Be(2);
        revision.Status.Should().Be(BudgetVersionStatus.Draft);
        definition.RejectionReason.Should().BeNull();
    }

    [Fact]
    public void RevisedVersion_Should_BeEditable_And_Resubmittable()
    {
        var definition = FrozenDefinition();
        definition.CreateRevision(ActorId);

        definition.AddLine(Line(250m), ActorId);
        definition.Submit(ActorId);

        definition.CurrentVersion.Lines.Should().HaveCount(2);
        definition.CurrentVersion.TotalAmount.Should().Be(350m);
        definition.Status.Should().Be(BudgetDefinitionStatus.PendingApproval);
    }

    [Fact]
    public void ExactlyOneVersion_Should_BeCurrent_AcrossManyRevisions()
    {
        var definition = FrozenDefinition();

        for (var revision = 0; revision < 3; revision++)
        {
            definition.CreateRevision(ActorId);
            definition.Submit(ActorId);
            definition.AttachWorkflowInstance(Guid.NewGuid(), ActorId);
            definition.Approve(ActorId);
            definition.FreezeCurrentVersion(ActorId);
        }

        definition.Versions.Should().HaveCount(4);
        definition.Versions.Count(v => v.IsCurrent).Should().Be(1);
        definition.CurrentVersion.VersionNumber.Should().Be(4);
    }
}
