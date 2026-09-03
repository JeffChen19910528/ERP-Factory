using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.SharedKernel.Exceptions;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using BudgetCategory = global::ERP.Modules.Finance.Domain.Budget.BudgetCategory;
using BudgetDefinitionAggregate = global::ERP.Modules.Finance.Domain.Budget.BudgetDefinition;
using BudgetVersionEntity = global::ERP.Modules.Finance.Domain.Budget.BudgetVersion;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IBudgetDefinitionRepository = global::ERP.Modules.Finance.Domain.Budget.IBudgetDefinitionRepository;
using ILedgerBalanceRepository = global::ERP.Modules.Finance.Domain.LedgerBalances.ILedgerBalanceRepository;

namespace ERP.Modules.Finance.Application.Budget.Services;

/// <summary>The Budget-side grouping plus the LedgerBalance-derived Actual, shared verbatim by the Budget vs
/// Actual, Utilization and Variance queries so all three are guaranteed to be computed from the identical two
/// numbers (docs/specifications/usecases/finance/BudgetManagement.md, Business Rules 8-10).</summary>
public sealed record BudgetComparison(
    BudgetDefinitionAggregate Definition, BudgetVersionEntity Version, IReadOnlyList<BudgetVsActualRowDto> Rows)
{
    public decimal TotalBudgetAmount => Rows.Sum(r => r.BudgetAmount);

    public decimal TotalActualAmount => Rows.Sum(r => r.ActualAmount);
}

/// <summary>The optional narrowing every comparison query accepts. A Department or Category filter narrows
/// the Budget side only: LedgerBalance carries no Department/Cost Center/Project dimension today, so Actual
/// below the Account/Fiscal Period grain is a documented, intentional limitation rather than a silently
/// invented actual-side dimension (Constraints, Risk).</summary>
public sealed record BudgetComparisonFilter(Guid? BudgetVersionId, Guid? FiscalPeriodId, Guid? DepartmentId, BudgetCategory? Category);

/// <summary>
/// Materializes a Budget Version's own (bounded, per-Version) Line collection into an Account-grained
/// comparison against the LedgerBalance projection. Budget never reads raw Journal Entries and never
/// aggregates a second ledger of its own - LedgerBalance is the sole source of Actual (Business Goal,
/// Business Rule 8). The Account/Fiscal-Period grouping is materialized in memory over a LedgerBalance batch
/// fetch, the same "correctness over raw query-count efficiency" tradeoff LedgerBalancePostingService already
/// documents for itself (Constraints).
/// </summary>
public sealed class BudgetActualResolver(
    IBudgetDefinitionRepository budgetDefinitionRepository,
    IAccountRepository accountRepository,
    ILedgerBalanceRepository ledgerBalanceRepository)
{
    public async Task<BudgetComparison> ResolveAsync(
        Guid companyId, Guid budgetDefinitionId, BudgetComparisonFilter filter, CancellationToken cancellationToken)
    {
        var definition = await budgetDefinitionRepository.GetByIdAsync(budgetDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("BudgetDefinition", budgetDefinitionId);

        definition.EnsureBelongsToCompany(companyId);

        var version = ResolveVersion(definition, filter.BudgetVersionId);

        var lines = version.Lines.AsEnumerable();

        if (filter.FiscalPeriodId.HasValue)
        {
            lines = lines.Where(l => l.FiscalPeriodId == filter.FiscalPeriodId.Value);
        }

        if (filter.DepartmentId.HasValue)
        {
            lines = lines.Where(l => l.DepartmentId == filter.DepartmentId.Value);
        }

        if (filter.Category.HasValue)
        {
            lines = lines.Where(l => l.Category == filter.Category.Value);
        }

        var groupedByAccount = lines
            .GroupBy(l => l.AccountId)
            .OrderBy(g => g.Key)
            .ToList();

        var rows = new List<BudgetVsActualRowDto>(groupedByAccount.Count);

        foreach (var accountGrouping in groupedByAccount)
        {
            var account = await accountRepository.GetByIdAsync(accountGrouping.Key, cancellationToken);
            if (account is null || account.CompanyId != companyId)
            {
                continue;
            }

            var budgetAmount = accountGrouping.Sum(l => l.Amount);
            var actualAmount = 0m;

            foreach (var fiscalPeriodId in accountGrouping.Select(l => l.FiscalPeriodId).Distinct())
            {
                var balance = await ledgerBalanceRepository.GetByAccountAndPeriodAsync(
                    companyId, accountGrouping.Key, fiscalPeriodId, cancellationToken);

                if (balance is null)
                {
                    // No posted activity for this Account/Period at all - Actual is 0, never null and never
                    // an error (Edge Cases).
                    continue;
                }

                actualAmount += NetMovement(balance.PeriodDebitTotal, balance.PeriodCreditTotal, account.AccountGroup);
            }

            rows.Add(new BudgetVsActualRowDto(
                account.Id, account.AccountCode, account.AccountName, account.AccountGroup.ToString(), budgetAmount, actualAmount));
        }

        return new BudgetComparison(definition, version, rows);
    }

    /// <summary>Signed in the Account's own normal-balance direction, the identical convention
    /// LedgerBalance.ApplyPosting and Trial Balance already use (Business Rule 8).</summary>
    private static decimal NetMovement(decimal debitTotal, decimal creditTotal, AccountGroup accountGroup) =>
        accountGroup switch
        {
            AccountGroup.Asset or AccountGroup.Expense => debitTotal - creditTotal,
            _ => creditTotal - debitTotal
        };

    private static BudgetVersionEntity ResolveVersion(BudgetDefinitionAggregate definition, Guid? budgetVersionId)
    {
        if (!budgetVersionId.HasValue)
        {
            return definition.CurrentVersion;
        }

        return definition.Versions.FirstOrDefault(v => v.Id == budgetVersionId.Value)
            ?? throw new EntityNotFoundException("BudgetVersion", budgetVersionId.Value);
    }
}
