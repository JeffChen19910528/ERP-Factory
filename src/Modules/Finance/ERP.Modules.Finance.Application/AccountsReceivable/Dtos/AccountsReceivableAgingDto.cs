namespace ERP.Modules.Finance.Application.AccountsReceivable.Dtos;

/// <summary>One row per Customer - buckets every Approved Invoice's own net outstanding (TotalAmount -
/// ReceivedAmount - approved Credit Notes + approved Debit Notes) by DueDate vs an as-of date (docs/
/// specifications/usecases/finance/AccountsReceivable.md, Business Rule 9). Fully collected Invoices are
/// excluded.</summary>
public sealed record AccountsReceivableAgingRowDto(
    Guid CustomerId, decimal Current, decimal Days1To30, decimal Days31To60, decimal Days61To90, decimal Days90Plus, decimal Total);

public sealed record AccountsReceivableAgingDto(IReadOnlyList<AccountsReceivableAgingRowDto> Rows, decimal Total);
