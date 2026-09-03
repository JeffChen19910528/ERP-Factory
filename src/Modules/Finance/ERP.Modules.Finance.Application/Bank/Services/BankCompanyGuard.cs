using ERP.SharedKernel.Exceptions;
using BankAccountAggregate = global::ERP.Modules.Finance.Domain.Bank.BankAccount;
using BankPeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Bank.BankPeriodClosing;
using BankReconciliationAggregate = global::ERP.Modules.Finance.Domain.Bank.BankReconciliation;
using BankStatementAggregate = global::ERP.Modules.Finance.Domain.Bank.BankStatement;
using BankTransactionAggregate = global::ERP.Modules.Finance.Domain.Bank.BankTransaction;

namespace ERP.Modules.Finance.Application.Bank.Services;

public static class BankCompanyGuard
{
    public static void EnsureBelongsToCompany(this BankAccountAggregate account, Guid companyId)
    {
        if (account.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BankAccount", account.Id);
        }
    }

    public static void EnsureBelongsToCompany(this BankTransactionAggregate transaction, Guid companyId)
    {
        if (transaction.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BankTransaction", transaction.Id);
        }
    }

    public static void EnsureBelongsToCompany(this BankStatementAggregate statement, Guid companyId)
    {
        if (statement.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BankStatement", statement.Id);
        }
    }

    public static void EnsureBelongsToCompany(this BankReconciliationAggregate reconciliation, Guid companyId)
    {
        if (reconciliation.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BankReconciliation", reconciliation.Id);
        }
    }

    public static void EnsureBelongsToCompany(this BankPeriodClosingAggregate closing, Guid companyId)
    {
        if (closing.CompanyId != companyId)
        {
            throw new EntityNotFoundException("BankPeriodClosing", closing.Id);
        }
    }
}
