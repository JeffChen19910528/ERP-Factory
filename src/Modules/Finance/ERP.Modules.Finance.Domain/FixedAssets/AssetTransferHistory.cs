using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.FixedAssets;

/// <summary>Owned child of FixedAsset - append-only, one row per Transfer, never edited or deleted
/// (docs/specifications/usecases/finance/FixedAssetManagement.md, Domain Model).</summary>
public sealed class AssetTransferHistory : Entity<Guid>
{
    public Guid FixedAssetId { get; private set; }

    public DateTimeOffset TransferDate { get; private set; }

    public string? FromLocation { get; private set; }

    public string? ToLocation { get; private set; }

    public Guid? FromDepartmentId { get; private set; }

    public Guid? ToDepartmentId { get; private set; }

    public string? FromCustodianName { get; private set; }

    public string? ToCustodianName { get; private set; }

    public string? Reason { get; private set; }

    public Guid PerformedByUserId { get; private set; }

    private AssetTransferHistory()
    {
    }

    internal AssetTransferHistory(
        Guid fixedAssetId, string? fromLocation, string? toLocation, Guid? fromDepartmentId, Guid? toDepartmentId,
        string? fromCustodianName, string? toCustodianName, string? reason, Guid performedByUserId)
        : base(Guid.NewGuid())
    {
        FixedAssetId = fixedAssetId;
        TransferDate = DateTimeOffset.UtcNow;
        FromLocation = fromLocation;
        ToLocation = toLocation;
        FromDepartmentId = fromDepartmentId;
        ToDepartmentId = toDepartmentId;
        FromCustodianName = fromCustodianName;
        ToCustodianName = toCustodianName;
        Reason = reason;
        PerformedByUserId = performedByUserId;
    }
}
