using ERP.Modules.Finance.Application.FixedAssets.Dtos;
using FixedAssetAggregate = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAsset;

namespace ERP.Modules.Finance.Application.FixedAssets.Mapping;

public static class FixedAssetMapping
{
    public static FixedAssetDto ToDto(this FixedAssetAggregate asset) =>
        new(
            asset.Id, asset.AssetNumber, asset.AssetName, asset.AssetCategoryId, asset.AcquisitionDate, asset.AcquisitionCost,
            asset.AdditionalCost, asset.CapitalizedCost, asset.CapitalizedCostAsPosted, asset.SupplierId, asset.SupplierInvoiceId,
            asset.WarehouseLocationId, asset.LocationDescription, asset.DepartmentId, asset.CustodianName, asset.CurrencyId,
            asset.Status.ToString(), asset.WorkflowInstanceId, asset.CapitalizationVoucherId, asset.DisposalVoucherId, asset.DisposalDate,
            asset.DisposalProceeds, asset.DisposalReason, asset.RetirementDate, asset.RetirementReason, asset.Remark);

    public static FixedAssetHistoryDto ToHistoryDto(this FixedAssetAggregate asset) =>
        new(
            asset.Id,
            asset.TransferHistory
                .Select(h => new AssetTransferHistoryDto(
                    h.Id, h.TransferDate, h.FromLocation, h.ToLocation, h.FromDepartmentId, h.ToDepartmentId, h.FromCustodianName,
                    h.ToCustodianName, h.Reason, h.PerformedByUserId))
                .ToList(),
            asset.ValuationHistory
                .Select(h => new AssetValuationHistoryDto(h.Id, h.ValuationDate, h.PreviousValue, h.NewValue, h.RevaluationReason, h.AppraisedBy, h.PerformedByUserId))
                .ToList(),
            asset.StatusHistory
                .Select(h => new AssetStatusHistoryDto(h.Id, h.FromStatus.ToString(), h.ToStatus.ToString(), h.ChangedAtUtc, h.ChangedByUserId, h.Reason))
                .ToList());
}
