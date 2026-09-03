namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>A Bank Statement is an immutable, imported, external document - Imported is a terminal status; a
/// mis-imported statement is corrected by importing a corrected file, never by editing an existing one
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 7).</summary>
public enum BankStatementStatus
{
    Imported = 0
}
