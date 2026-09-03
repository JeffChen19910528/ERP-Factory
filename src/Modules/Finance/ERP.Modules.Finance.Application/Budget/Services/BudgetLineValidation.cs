using ERP.Modules.Finance.Application.Budget.Dtos;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.SharedKernel.Exceptions;
using AccountStatus = global::ERP.Modules.Finance.Domain.Accounts.AccountStatus;
using BudgetLineInput = global::ERP.Modules.Finance.Domain.Budget.BudgetLineInput;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Budget.Services;

/// <summary>
/// A Budget-local mirror of VoucherLineAccountValidation, not a reuse of it - the two features stay
/// independently evolvable even though both guard the same posting-allowed/Active Account invariant
/// (docs/specifications/usecases/finance/BudgetManagement.md, Business Rule 3). Adds the two dimensions a
/// Voucher Line has no concept of: the Fiscal Period must belong to the Definition's own Fiscal Year, and an
/// optional Department must exist and be Active in the Organization module, validated through the exact
/// validation-port pattern Purchase Request already established.
/// </summary>
public sealed class BudgetLineValidation(
    IAccountRepository accountRepository,
    IDepartmentValidationService departmentValidationService,
    ICurrencyValidationService currencyValidationService)
{
    public async Task<IReadOnlyList<BudgetLineInput>> ValidateAndBuildAsync(
        Guid companyId, FiscalYearAggregate fiscalYear, IReadOnlyCollection<BudgetLineRequest> lines, CancellationToken cancellationToken)
    {
        var inputs = new List<BudgetLineInput>(lines.Count);

        foreach (var line in lines)
        {
            await ValidateAccountAsync(companyId, line.AccountId, cancellationToken);
            ValidateFiscalPeriod(fiscalYear, line.FiscalPeriodId);
            await ValidateDepartmentAsync(line.DepartmentId, cancellationToken);
            await ValidateCurrencyAsync(line.CurrencyId, cancellationToken);

            inputs.Add(new BudgetLineInput(
                line.AccountId, line.FiscalPeriodId, line.DepartmentId, line.CostCenter, line.Project, line.CurrencyId, line.Amount,
                line.Category));
        }

        return inputs;
    }

    private async Task ValidateAccountAsync(Guid companyId, Guid accountId, CancellationToken cancellationToken)
    {
        var account = await accountRepository.GetByIdAsync(accountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", accountId);

        if (account.CompanyId != companyId)
        {
            throw new EntityNotFoundException("Account", accountId);
        }

        if (!account.IsPostingAllowed)
        {
            throw new BusinessRuleViolationException("ACCOUNT_NOT_POSTING_ALLOWED", $"Account '{account.AccountCode}' does not allow posting.");
        }

        if (account.Status != AccountStatus.Active)
        {
            throw new BusinessRuleViolationException("ACCOUNT_NOT_ACTIVE", $"Account '{account.AccountCode}' is not Active.");
        }
    }

    private static void ValidateFiscalPeriod(FiscalYearAggregate fiscalYear, Guid fiscalPeriodId)
    {
        if (fiscalYear.Periods.All(p => p.Id != fiscalPeriodId))
        {
            throw new BusinessRuleViolationException(
                "FISCAL_PERIOD_NOT_IN_FISCAL_YEAR",
                "A Budget Line's Fiscal Period must belong to the Budget Definition's own Fiscal Year.");
        }
    }

    private async Task ValidateDepartmentAsync(Guid? departmentId, CancellationToken cancellationToken)
    {
        if (!departmentId.HasValue)
        {
            return;
        }

        var department = await departmentValidationService.GetAsync(departmentId.Value, cancellationToken);

        if (!department.Exists)
        {
            throw new DomainException("DEPARTMENT_NOT_FOUND", "The referenced Department does not exist.");
        }

        if (!department.IsActive)
        {
            throw new BusinessRuleViolationException("DEPARTMENT_NOT_ACTIVE", "Department must be Active to be used on a Budget Line.");
        }
    }

    private async Task ValidateCurrencyAsync(Guid? currencyId, CancellationToken cancellationToken)
    {
        if (!currencyId.HasValue)
        {
            return;
        }

        var currency = await currencyValidationService.GetAsync(currencyId.Value, cancellationToken);

        if (!currency.Exists)
        {
            throw new DomainException("CURRENCY_NOT_FOUND", "The referenced Currency does not exist.");
        }

        if (!currency.IsActive)
        {
            throw new BusinessRuleViolationException("CURRENCY_NOT_ACTIVE", "Currency must be Active.");
        }
    }
}
