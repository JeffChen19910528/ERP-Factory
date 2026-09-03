namespace ERP.Modules.Finance.Application.AccountsPayable.Dtos;

/// <summary>One row per Supplier - buckets every Approved Invoice's own net outstanding (TotalAmount -
/// PaidAmount - approved Credit Notes + approved Debit Notes) by DueDate vs an as-of date (docs/
/// specifications/usecases/finance/AccountsPayable.md, Business Rule 9). Fully paid Invoices are
/// excluded.</summary>
public sealed record AccountsPayableAgingRowDto(
    Guid SupplierId, decimal Current, decimal Days1To30, decimal Days31To60, decimal Days61To90, decimal Days90Plus, decimal Total);

public sealed record AccountsPayableAgingDto(IReadOnlyList<AccountsPayableAgingRowDto> Rows, decimal Total);
