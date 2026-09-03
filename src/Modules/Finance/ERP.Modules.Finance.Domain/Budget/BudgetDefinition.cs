using ERP.Modules.Finance.Domain.Budget.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Budget;

/// <summary>
/// Aggregate Root. Company-owned planning header for exactly one Fiscal Year, owning a collection of
/// <see cref="BudgetVersion"/>, each of which owns its own <see cref="BudgetLine"/> collection
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 1). Budget owns planning and
/// control data only: it never writes to General Ledger, Journal or Voucher, and never creates a Journal
/// Entry - Actual amounts are always derived read-only from the existing LedgerBalance projection by the
/// Application layer's own Budget vs Actual/Utilization/Variance queries.
///
/// Every mutation is routed through the current Version so the "exactly one current Version" invariant and
/// the Frozen lock can never be bypassed. Fiscal Year existence/Open status/Company membership, Account
/// posting-allowed/Active validation, Fiscal Period membership of the Definition's own Fiscal Year,
/// Department and Currency validation, and starting the actual Workflow approval instance are all the
/// Application layer's own responsibility.
/// </summary>
public sealed class BudgetDefinition : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<BudgetVersion> _versions = [];

    public string Name { get; private set; } = null!;

    /// <summary>Immutable after Create - re-targeting a Budget at a different Fiscal Year is a new
    /// Definition, never an edit (Business Rule 1).</summary>
    public Guid FiscalYearId { get; private set; }

    public BudgetScenario Scenario { get; private set; }

    public BudgetDefinitionStatus Status { get; private set; }

    public string? Description { get; private set; }

    public Guid? WorkflowInstanceId { get; private set; }

    public string? RejectionReason { get; private set; }

    public IReadOnlyCollection<BudgetVersion> Versions => _versions.AsReadOnly();

    /// <summary>The single non-Superseded Version every mutation and every Budget vs Actual comparison
    /// defaults to (Business Rule 2).</summary>
    public BudgetVersion CurrentVersion =>
        _versions.FirstOrDefault(v => v.IsCurrent)
        ?? throw new DomainException("BUDGET_DEFINITION_HAS_NO_CURRENT_VERSION", "This Budget Definition has no current Version.");

    private BudgetDefinition()
    {
    }

    private BudgetDefinition(
        Guid id, Guid tenantId, Guid companyId, string name, Guid fiscalYearId, BudgetScenario scenario, string? description, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        Name = name;
        FiscalYearId = fiscalYearId;
        Scenario = scenario;
        Description = description;
        Status = BudgetDefinitionStatus.Draft;
        MarkCreated(createdBy);
    }

    /// <summary>Creates the Definition together with Version 1 as Draft holding zero Lines - Lines are added
    /// afterwards through AddLine/AllocateLines (Business Rule 5).</summary>
    public static BudgetDefinition Create(
        Guid tenantId, Guid companyId, string name, Guid fiscalYearId, BudgetScenario scenario, string? description, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("BUDGET_DEFINITION_NAME_REQUIRED", "A Budget Definition Name is required.");
        }

        if (fiscalYearId == Guid.Empty)
        {
            throw new DomainException("BUDGET_DEFINITION_FISCAL_YEAR_REQUIRED", "A Fiscal Year is required.");
        }

        var definition = new BudgetDefinition(
            Guid.NewGuid(), tenantId, companyId, name.Trim(), fiscalYearId, scenario,
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(), createdBy);

        var firstVersion = new BudgetVersion(definition.Id, FirstVersionNumber, createdFromVersionId: null);
        definition._versions.Add(firstVersion);

        definition.RaiseDomainEvent(new BudgetDefinitionCreated(
            definition.Id, tenantId, companyId, fiscalYearId, firstVersion.Id, firstVersion.VersionNumber));

        return definition;
    }

    public void AddLine(BudgetLineInput input, Guid actorId)
    {
        var version = CurrentVersion;
        var line = version.AddLine(input);

        MarkUpdated(actorId);
        RaiseDomainEvent(new BudgetLineAdded(Id, version.Id, line.Id, line.AccountId, line.FiscalPeriodId, line.Amount));
    }

    /// <summary>Bulk replace of the current Draft Version's own Lines (Business Rule 4) - an Application-layer
    /// convenience over the same per-Line invariants AddLine already enforces, not a second domain concept.</summary>
    public void AllocateLines(IReadOnlyCollection<BudgetLineInput> inputs, Guid actorId)
    {
        var version = CurrentVersion;
        version.ReplaceLines(inputs);

        MarkUpdated(actorId);
        RaiseDomainEvent(new BudgetLinesAllocated(Id, version.Id, version.Lines.Count, version.TotalAmount));
    }

    /// <summary>Draft -&gt; PendingApproval for both the Definition and its current Version. The Application
    /// layer starts a real Workflow approval instance immediately after this call, then calls
    /// <see cref="AttachWorkflowInstance"/> in the same handler (Business Rule 6), exactly as Voucher's own
    /// Submit does.</summary>
    public void Submit(Guid actorId)
    {
        var version = CurrentVersion;
        version.Submit();

        Status = BudgetDefinitionStatus.PendingApproval;
        RejectionReason = null;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BudgetDefinitionSubmitted(Id, version.Id));
    }

    public void AttachWorkflowInstance(Guid workflowInstanceId, Guid actorId)
    {
        if (Status != BudgetDefinitionStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "BUDGET_DEFINITION_INVALID_TRANSITION",
                "A Workflow instance can only be attached to a PendingApproval Budget Definition.");
        }

        WorkflowInstanceId = workflowInstanceId;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BudgetDefinitionWorkflowInstanceAttached(Id, workflowInstanceId));
    }

    /// <summary>Called only from BudgetDefinitionWorkflowOutcomeHandler - there is no Finance-side Approve
    /// endpoint, mirroring Voucher's own precedent exactly (Business Rule 6).</summary>
    public void Approve(Guid actorId)
    {
        var version = CurrentVersion;
        version.Approve();

        Status = BudgetDefinitionStatus.Approved;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BudgetDefinitionApproved(Id, version.Id));
    }

    /// <summary>Called only from BudgetDefinitionWorkflowOutcomeHandler (Business Rule 6).</summary>
    public void Reject(string reason, Guid actorId)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("BUDGET_DEFINITION_REJECTION_REASON_REQUIRED", "A Rejection Reason is required.");
        }

        var version = CurrentVersion;
        version.Reject();

        Status = BudgetDefinitionStatus.Rejected;
        RejectionReason = reason.Trim();
        MarkUpdated(actorId);
        RaiseDomainEvent(new BudgetDefinitionRejected(Id, version.Id, RejectionReason));
    }

    /// <summary>Approved -&gt; Frozen. A Frozen Version accepts no further Line change at all - this feature's
    /// own equivalent of a Fiscal Period lock (Business Rule 7).</summary>
    public void FreezeCurrentVersion(Guid actorId)
    {
        var version = CurrentVersion;
        version.Freeze();

        Status = BudgetDefinitionStatus.Frozen;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BudgetVersionFrozen(Id, version.Id));
    }

    /// <summary>
    /// Supersede-and-replay, mirroring RFQ's own Revision mechanism exactly (Business Rule 7): the current
    /// Version is marked Superseded and retained forever, and a new Draft Version numbered
    /// VersionNumber + 1 is created with CreatedFromVersionId set and every Line deep-copied from the source
    /// unchanged, ready to be edited and re-submitted through the ordinary Submit/Approve/Freeze cycle.
    /// Permitted from a Frozen Version (the ordinary revision path) and from a Rejected one (the retry path
    /// Business Rule 6 calls for); any other state is BUDGET_VERSION_NOT_FROZEN.
    /// </summary>
    public BudgetVersion CreateRevision(Guid actorId)
    {
        var source = CurrentVersion;

        if (source.Status is not (BudgetVersionStatus.Frozen or BudgetVersionStatus.Rejected))
        {
            throw new BusinessRuleViolationException(
                "BUDGET_VERSION_NOT_FROZEN", "Only a Frozen or Rejected Budget Version can be Revised.");
        }

        source.MarkSuperseded();

        var revision = new BudgetVersion(Id, source.VersionNumber + 1, source.Id);
        revision.AdoptCopiedLines(source.CopyLinesTo(revision));
        _versions.Add(revision);

        Status = BudgetDefinitionStatus.Revising;
        WorkflowInstanceId = null;
        RejectionReason = null;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BudgetRevisionCreated(Id, source.Id, revision.Id, revision.VersionNumber));

        return revision;
    }

    private const int FirstVersionNumber = 1;
}
