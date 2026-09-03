namespace ERP.Modules.Finance.Domain.Budget;

/// <summary>
/// A small fixed classification vocabulary for a Budget Definition, modeled as a Domain-layer enum rather
/// than a CRUD master-data aggregate with no behavior of its own - the identical reasoning
/// Account.AccountGroup/AccountCategory already applies (docs/specifications/usecases/finance/
/// BudgetManagement.md, Business Rule 1).
/// </summary>
public enum BudgetScenario
{
    Baseline = 0,
    Optimistic = 1,
    Pessimistic = 2,
    Revised = 3
}
