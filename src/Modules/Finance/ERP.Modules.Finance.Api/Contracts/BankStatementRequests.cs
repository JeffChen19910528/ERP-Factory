namespace ERP.Modules.Finance.Api.Contracts;

/// <summary>Multipart form fields alongside the uploaded CSV file for POST .../bank-statements/import
/// (docs/specifications/usecases/finance/BankManagement.md, API Candidates). CSV columns: Date, Description,
/// Amount, Reference (Constraints - the only import format this sprint).</summary>
public sealed record ImportBankStatementRequest(
    Guid BankAccountId, DateOnly StatementDate, DateOnly PeriodStartDate, DateOnly PeriodEndDate, decimal OpeningBalance,
    decimal ClosingBalance);
