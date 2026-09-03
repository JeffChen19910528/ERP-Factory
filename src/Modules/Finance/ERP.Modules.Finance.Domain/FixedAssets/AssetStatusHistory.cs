using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.FixedAssets;

/// <summary>Owned child of FixedAsset - append-only, one row per lifecycle transition; the canonical Asset
/// History requirement, a superset of what AssetTransferHistory/AssetValuationHistory already narrate for
/// their own transition types (docs/specifications/usecases/finance/FixedAssetManagement.md, Domain
/// Model).</summary>
public sealed class AssetStatusHistory : Entity<Guid>
{
    public Guid FixedAssetId { get; private set; }

    public FixedAssetStatus FromStatus { get; private set; }

    public FixedAssetStatus ToStatus { get; private set; }

    public DateTimeOffset ChangedAtUtc { get; private set; }

    public Guid ChangedByUserId { get; private set; }

    public string? Reason { get; private set; }

    private AssetStatusHistory()
    {
    }

    internal AssetStatusHistory(Guid fixedAssetId, FixedAssetStatus fromStatus, FixedAssetStatus toStatus, Guid changedByUserId, string? reason)
        : base(Guid.NewGuid())
    {
        FixedAssetId = fixedAssetId;
        FromStatus = fromStatus;
        ToStatus = toStatus;
        ChangedAtUtc = DateTimeOffset.UtcNow;
        ChangedByUserId = changedByUserId;
        Reason = reason;
    }
}
