namespace ERP.Modules.Finance.Application.AccountsReceivable.Dtos;

/// <summary>One row per Approved Invoice/Note for one Customer, chronological, plus a running balance
/// (docs/specifications/usecases/finance/AccountsReceivable.md, Business Rule 10) - mirrors Vendor
/// Statement's own rows-plus-totals shape.</summary>
public sealed record CustomerStatementRowDto(
    Guid Id, string DocumentType, string DocumentNumber, DateOnly Date, string Description, decimal Amount, decimal RunningBalance);

public sealed record CustomerStatementDto(Guid CustomerId, IReadOnlyList<CustomerStatementRowDto> Rows, decimal ClosingBalance);
