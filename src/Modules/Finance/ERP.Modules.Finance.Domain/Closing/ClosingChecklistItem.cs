using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Closing;

/// <summary>Owned child of <see cref="PeriodClosing"/> - an append-only snapshot, computed once at readiness-
/// check time and never recomputed after PendingApproval (docs/specifications/usecases/finance/
/// FinancialClosing.md, Domain Model) - an approver must review the exact checklist that was true at Submit
/// time, not a live-recomputed one that could have silently changed.</summary>
public sealed class ClosingChecklistItem : Entity<Guid>
{
    public Guid PeriodClosingId { get; private set; }

    public ClosingChecklistItemType ItemType { get; private set; }

    public ClosingChecklistResult Result { get; private set; }

    public string Detail { get; private set; } = null!;

    /// <summary>Set only when a Closing Officer explicitly overrides a Failed item at Submit time
    /// (Business Rule 4) - a Failed item with no override blocks Submit entirely.</summary>
    public string? OverrideJustification { get; private set; }

    private ClosingChecklistItem()
    {
    }

    internal ClosingChecklistItem(Guid periodClosingId, ClosingChecklistItemType itemType, ClosingChecklistResult result, string detail)
        : base(Guid.NewGuid())
    {
        PeriodClosingId = periodClosingId;
        ItemType = itemType;
        Result = result;
        Detail = detail;
    }

    /// <summary>PERIOD_CLOSING_OVERRIDE_ON_NON_FAILED_ITEM: an override only ever means something on a
    /// genuinely Failed item (Edge Cases).</summary>
    internal void ApplyOverride(string overrideJustification)
    {
        if (Result != ClosingChecklistResult.Failed)
        {
            throw new BusinessRuleViolationException(
                "PERIOD_CLOSING_OVERRIDE_ON_NON_FAILED_ITEM", "An Override Justification can only be supplied for a Failed Checklist item.");
        }

        if (string.IsNullOrWhiteSpace(overrideJustification))
        {
            throw new DomainException("PERIOD_CLOSING_OVERRIDE_JUSTIFICATION_REQUIRED", "A non-empty Override Justification is required.");
        }

        OverrideJustification = overrideJustification.Trim();
    }
}
