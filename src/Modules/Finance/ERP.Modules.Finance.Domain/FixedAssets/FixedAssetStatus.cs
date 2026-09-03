namespace ERP.Modules.Finance.Domain.FixedAssets;

/// <summary>Draft -> Acquired -> InService -> Disposed/Retired (docs/specifications/usecases/finance/
/// FixedAssetManagement.md, Lifecycle). "Capitalized" is deliberately not a persisted member of this enum -
/// it is the transition moment inside <see cref="FixedAsset.Capitalize"/> itself (posting succeeds =>
/// Status jumps straight from Acquired to InService in one atomic call), matching the spec's own "Capitalized
/// itself is not a separately-observable persisted state" instruction. While a Capitalization/Disposal
/// approval is pending, Status intentionally stays at its pre-submission value (Acquired/InService) -
/// <see cref="FixedAsset.WorkflowInstanceId"/> being non-null is what marks "pending", and optimistic
/// concurrency (RowVersion) at the repository layer is what actually prevents a second concurrent Submit
/// call, exactly the way the spec's own Edge Cases section describes it.</summary>
public enum FixedAssetStatus
{
    Draft = 0,
    Acquired = 1,
    InService = 2,
    Disposed = 3,
    Retired = 4
}
