namespace ERP.Modules.Finance.Application.AccountsPayable.Dtos;

/// <summary>One row per Approved Invoice/Note for one Supplier, chronological, plus a running balance
/// (docs/specifications/usecases/finance/AccountsPayable.md, Business Rule 10) - mirrors Journal Register's
/// own rows-plus-totals shape.</summary>
public sealed record VendorStatementRowDto(
    Guid Id, string DocumentType, string DocumentNumber, DateOnly Date, string Description, decimal Amount, decimal RunningBalance);

public sealed record VendorStatementDto(Guid SupplierId, IReadOnlyList<VendorStatementRowDto> Rows, decimal ClosingBalance);
