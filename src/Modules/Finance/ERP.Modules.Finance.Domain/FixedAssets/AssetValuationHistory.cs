using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.FixedAssets;

/// <summary>Owned child of FixedAsset - append-only, one row per Revalue, never edited or deleted. Distinct
/// from AdditionalCost: Revaluation records an independent fair-value assessment (up or down), Additional
/// Cost records a further capitalized spend (docs/specifications/usecases/finance/FixedAssetManagement.md,
/// Domain Model).</summary>
public sealed class AssetValuationHistory : Entity<Guid>
{
    public Guid FixedAssetId { get; private set; }

    public DateTimeOffset ValuationDate { get; private set; }

    public decimal PreviousValue { get; private set; }

    public decimal NewValue { get; private set; }

    public string? RevaluationReason { get; private set; }

    public string? AppraisedBy { get; private set; }

    public Guid PerformedByUserId { get; private set; }

    private AssetValuationHistory()
    {
    }

    internal AssetValuationHistory(
        Guid fixedAssetId, decimal previousValue, decimal newValue, string? revaluationReason, string? appraisedBy,
        Guid performedByUserId)
        : base(Guid.NewGuid())
    {
        FixedAssetId = fixedAssetId;
        ValuationDate = DateTimeOffset.UtcNow;
        PreviousValue = previousValue;
        NewValue = newValue;
        RevaluationReason = revaluationReason;
        AppraisedBy = appraisedBy;
        PerformedByUserId = performedByUserId;
    }
}
