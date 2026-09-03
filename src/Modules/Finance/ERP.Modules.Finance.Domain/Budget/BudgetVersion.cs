using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Budget;

/// <summary>
/// Owned child entity of <see cref="BudgetDefinition"/>, itself owning a collection of <see cref="BudgetLine"/>
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 2). A Definition accumulates many
/// Versions over its life; exactly one non-Superseded Version is <see cref="IsCurrent"/> at any time, and only
/// that current Version may be edited, submitted, approved or frozen. Every prior Version is retained
/// immutably for history - there is no hard delete anywhere in this feature. Carries its own
/// <see cref="RowVersion"/> concurrency token so a Freeze-vs-AddLine race on the same Version is rejected as a
/// standard optimistic-concurrency conflict (Business Rule 13); every transition here is driven through the
/// owning Definition, never called directly by the Application layer.
/// </summary>
public sealed class BudgetVersion : Entity<Guid>
{
    private readonly List<BudgetLine> _lines = [];

    public Guid BudgetDefinitionId { get; private set; }

    public int VersionNumber { get; private set; }

    public BudgetVersionStatus Status { get; private set; }

    public bool IsCurrent { get; private set; }

    public Guid? CreatedFromVersionId { get; private set; }

    /// <summary>SQL Server rowversion column mapped as a concurrency token, mirroring
    /// <see cref="AggregateRoot{TId}.RowVersion"/>'s own shape for this owned entity (Business Rule 13).</summary>
    public byte[] RowVersion { get; private set; } = [];

    public IReadOnlyCollection<BudgetLine> Lines => _lines.AsReadOnly();

    public decimal TotalAmount => _lines.Sum(l => l.Amount);

    private BudgetVersion()
    {
    }

    internal BudgetVersion(Guid budgetDefinitionId, int versionNumber, Guid? createdFromVersionId)
        : base(Guid.NewGuid())
    {
        BudgetDefinitionId = budgetDefinitionId;
        VersionNumber = versionNumber;
        Status = BudgetVersionStatus.Draft;
        IsCurrent = true;
        CreatedFromVersionId = createdFromVersionId;
    }

    internal BudgetLine AddLine(BudgetLineInput input)
    {
        EnsureEditable();

        var line = new BudgetLine(Id, input);
        _lines.Add(line);

        return line;
    }

    /// <summary>Bulk replace of a Draft Version's own Lines - the persistence layer's own owned-collection
    /// handling turns the cleared Lines into deletes of rows that only ever belonged to this still-unapproved
    /// Draft Version, never to an approved or frozen one (Business Rule 4).</summary>
    internal void ReplaceLines(IReadOnlyCollection<BudgetLineInput> inputs)
    {
        EnsureEditable();

        _lines.Clear();
        foreach (var input in inputs)
        {
            _lines.Add(new BudgetLine(Id, input));
        }
    }

    internal void Submit()
    {
        EnsureEditable();

        if (_lines.Count == 0)
        {
            throw new BusinessRuleViolationException(
                "BUDGET_VERSION_HAS_NO_LINES", "A Budget Version requires at least one Budget Line before it can be Submitted.");
        }

        Status = BudgetVersionStatus.PendingApproval;
    }

    internal void Approve()
    {
        if (Status != BudgetVersionStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "BUDGET_VERSION_INVALID_TRANSITION", "Only a PendingApproval Budget Version can be Approved.");
        }

        Status = BudgetVersionStatus.Approved;
    }

    internal void Reject()
    {
        if (Status != BudgetVersionStatus.PendingApproval)
        {
            throw new BusinessRuleViolationException(
                "BUDGET_VERSION_INVALID_TRANSITION", "Only a PendingApproval Budget Version can be Rejected.");
        }

        Status = BudgetVersionStatus.Rejected;
    }

    internal void Freeze()
    {
        if (Status != BudgetVersionStatus.Approved)
        {
            throw new BusinessRuleViolationException(
                "BUDGET_VERSION_NOT_APPROVED", "Only an Approved Budget Version can be Frozen.");
        }

        Status = BudgetVersionStatus.Frozen;
    }

    /// <summary>Marks this Version superseded by its own successor - retained forever, simply no longer
    /// current (Business Rule 7).</summary>
    internal void MarkSuperseded()
    {
        Status = BudgetVersionStatus.Superseded;
        IsCurrent = false;
    }

    internal IReadOnlyList<BudgetLine> CopyLinesTo(BudgetVersion target) =>
        [.. _lines.Select(l => l.CopyTo(target.Id))];

    internal void AdoptCopiedLines(IReadOnlyList<BudgetLine> lines) => _lines.AddRange(lines);

    /// <summary>A Frozen Version is this feature's own equivalent of a Fiscal Period lock: no Line may be
    /// added, changed or removed on it ever again (Business Rule 7).</summary>
    private void EnsureEditable()
    {
        if (Status == BudgetVersionStatus.Frozen)
        {
            throw new BusinessRuleViolationException(
                "BUDGET_VERSION_IS_FROZEN", "A Frozen Budget Version can no longer be changed.");
        }

        if (Status != BudgetVersionStatus.Draft)
        {
            throw new BusinessRuleViolationException(
                "BUDGET_VERSION_NOT_DRAFT", "Only a Draft Budget Version can be changed.");
        }
    }
}
