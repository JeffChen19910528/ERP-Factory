namespace ERP.Modules.Purchase.Domain.GoodsReceipts;

/// <summary>Never a boolean flag (docs/standards/database-standard.md). Header-level - see the BA spec's
/// "Inspection Status" section for why this is recorded once per Goods Receipt rather than per line.</summary>
public enum GoodsReceiptInspectionStatus
{
    Pending = 0,
    Passed = 1,
    Failed = 2
}
