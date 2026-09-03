namespace ERP.Modules.Finance.Domain.Budget;

/// <summary>
/// Optional classification of a single Budget Line, defaulting to <see cref="Other"/> when the caller does
/// not care to classify further - an enum for the same reason <see cref="BudgetScenario"/> is one
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 11).
/// </summary>
public enum BudgetCategory
{
    Other = 0,
    OperatingExpense = 1,
    CapitalExpenditure = 2,
    Revenue = 3
}
