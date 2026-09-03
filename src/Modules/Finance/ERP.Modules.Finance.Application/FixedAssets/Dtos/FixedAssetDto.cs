namespace ERP.Modules.Finance.Application.FixedAssets.Dtos;

public sealed record FixedAssetDto(
    Guid Id, string AssetNumber, string AssetName, Guid AssetCategoryId, DateOnly? AcquisitionDate, decimal AcquisitionCost,
    decimal AdditionalCost, decimal CapitalizedCost, decimal? CapitalizedCostAsPosted, Guid? SupplierId, Guid? SupplierInvoiceId,
    Guid? WarehouseLocationId, string? LocationDescription, Guid? DepartmentId, string? CustodianName, Guid? CurrencyId, string Status,
    Guid? WorkflowInstanceId, Guid? CapitalizationVoucherId, Guid? DisposalVoucherId, DateOnly? DisposalDate, decimal? DisposalProceeds,
    string? DisposalReason, DateOnly? RetirementDate, string? RetirementReason, string? Remark);

public sealed record AssetTransferHistoryDto(
    Guid Id, DateTimeOffset TransferDate, string? FromLocation, string? ToLocation, Guid? FromDepartmentId, Guid? ToDepartmentId,
    string? FromCustodianName, string? ToCustodianName, string? Reason, Guid PerformedByUserId);

public sealed record AssetValuationHistoryDto(
    Guid Id, DateTimeOffset ValuationDate, decimal PreviousValue, decimal NewValue, string? RevaluationReason, string? AppraisedBy,
    Guid PerformedByUserId);

public sealed record AssetStatusHistoryDto(
    Guid Id, string FromStatus, string ToStatus, DateTimeOffset ChangedAtUtc, Guid ChangedByUserId, string? Reason);

public sealed record FixedAssetHistoryDto(
    Guid FixedAssetId, IReadOnlyList<AssetTransferHistoryDto> TransferHistory, IReadOnlyList<AssetValuationHistoryDto> ValuationHistory,
    IReadOnlyList<AssetStatusHistoryDto> StatusHistory);
