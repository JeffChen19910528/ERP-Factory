using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Budget;

/// <summary>
/// Owned child entity of <see cref="BudgetVersion"/> - one row is one allocation cell (Account x Fiscal
/// Period x optional Department/Cost Center/Project/Currency x Amount), per docs/specifications/usecases/
/// finance/BudgetManagement.md Business Rule 3. Amount is always strictly positive: a reduction is expressed
/// by revising the Line's Amount downward in a new Version, never by a negative Line. Cost Center and Project
/// are plain strings because this platform has no master-data module for either today - the identical
/// convention Purchase Request's own CostCenter header field already uses. Account existence/
/// IsPostingAllowed/Active, Fiscal Period membership, Department and Currency validation are all the
/// Application layer's own responsibility.
/// </summary>
public sealed class BudgetLine : Entity<Guid>
{
    public Guid BudgetVersionId { get; private set; }

    public Guid AccountId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public Guid? DepartmentId { get; private set; }

    public string? CostCenter { get; private set; }

    public string? Project { get; private set; }

    public Guid? CurrencyId { get; private set; }

    public decimal Amount { get; private set; }

    public BudgetCategory Category { get; private set; }

    private BudgetLine()
    {
    }

    internal BudgetLine(Guid budgetVersionId, BudgetLineInput input)
        : base(Guid.NewGuid())
    {
        if (input.AccountId == Guid.Empty)
        {
            throw new DomainException("BUDGET_LINE_ACCOUNT_REQUIRED", "An Account is required on every Budget Line.");
        }

        if (input.FiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("BUDGET_LINE_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required on every Budget Line.");
        }

        if (input.Amount <= 0)
        {
            throw new BusinessRuleViolationException(
                "BUDGET_LINE_AMOUNT_MUST_BE_POSITIVE", "A Budget Line Amount must be greater than zero.");
        }

        BudgetVersionId = budgetVersionId;
        AccountId = input.AccountId;
        FiscalPeriodId = input.FiscalPeriodId;
        DepartmentId = input.DepartmentId;
        CostCenter = string.IsNullOrWhiteSpace(input.CostCenter) ? null : input.CostCenter.Trim();
        Project = string.IsNullOrWhiteSpace(input.Project) ? null : input.Project.Trim();
        CurrencyId = input.CurrencyId;
        Amount = input.Amount;
        Category = input.Category;
    }

    /// <summary>Deep-copies this Line onto a new Version, used only by <see cref="BudgetDefinition.CreateRevision"/>
    /// - the source Version's own Lines are never mutated or moved (Business Rule 7).</summary>
    internal BudgetLine CopyTo(Guid newBudgetVersionId) =>
        new(newBudgetVersionId, new BudgetLineInput(AccountId, FiscalPeriodId, DepartmentId, CostCenter, Project, CurrencyId, Amount, Category));
}

/// <summary>Creation input for a single Budget Line - the shape both AddBudgetLine and the bulk
/// AllocateLines Application commands funnel through, so both share one set of invariants (Business Rule 4).</summary>
public sealed record BudgetLineInput(
    Guid AccountId,
    Guid FiscalPeriodId,
    Guid? DepartmentId,
    string? CostCenter,
    string? Project,
    Guid? CurrencyId,
    decimal Amount,
    BudgetCategory Category = BudgetCategory.Other);
