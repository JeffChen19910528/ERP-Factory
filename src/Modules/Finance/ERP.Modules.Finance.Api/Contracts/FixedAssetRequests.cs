using DisposalKind = global::ERP.Modules.Finance.Domain.FixedAssets.DisposalKind;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateFixedAssetRequest(
    string AssetName, Guid AssetCategoryId, Guid? WarehouseLocationId, string? LocationDescription, Guid? DepartmentId,
    string? CustodianName, string? Remark);

public sealed record UpdateFixedAssetRequest(
    string AssetName, Guid? WarehouseLocationId, string? LocationDescription, Guid? DepartmentId, string? CustodianName, string? Remark);

public sealed record AcquireFixedAssetRequest(DateOnly AcquisitionDate, decimal AcquisitionCost, Guid? SupplierId, Guid? SupplierInvoiceId, Guid CurrencyId);

public sealed record AddAdditionalCostRequest(decimal Amount);

public sealed record SubmitFixedAssetCapitalizationRequest(Guid FiscalPeriodId, DateOnly PostingDate, Guid? OffsetAccountId);

public sealed record TransferFixedAssetRequest(string? ToLocation, Guid? ToDepartmentId, string? ToCustodianName, string? Reason);

public sealed record RevalueFixedAssetRequest(decimal NewValue, string? Reason, string? AppraisedBy);

public sealed record SubmitFixedAssetDisposalRequest(
    DisposalKind DisposalKind, decimal DisposalProceeds, string? Reason, Guid FiscalPeriodId, DateOnly PostingDate, Guid? OffsetAccountId,
    Guid GainLossAccountId);
