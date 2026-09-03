namespace ERP.Modules.Finance.Domain.AccountsReceivable;

/// <summary>Computed from ReceivedAmount vs TotalAmount, never stored (docs/specifications/usecases/
/// finance/AccountsReceivable.md, Business Rule 6).</summary>
public enum CustomerInvoiceCollectionStatus
{
    Uncollected = 0,
    PartiallyCollected = 1,
    Collected = 2
}
