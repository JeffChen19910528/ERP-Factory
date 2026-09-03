using ERP.SharedKernel.Exceptions;
using CashAccountAggregate = global::ERP.Modules.Finance.Domain.Cash.CashAccount;
using CashPeriodClosingAggregate = global::ERP.Modules.Finance.Domain.Cash.CashPeriodClosing;
using CashReconciliationAggregate = global::ERP.Modules.Finance.Domain.Cash.CashReconciliation;
using CashTransactionAggregate = global::ERP.Modules.Finance.Domain.Cash.CashTransaction;

namespace ERP.Modules.Finance.Application.Cash.Services;

public static class CashCompanyGuard
{
    public static void EnsureBelongsToCompany(this CashAccountAggregate account, Guid companyId)
    {
        if (account.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CashAccount", account.Id);
        }
    }

    public static void EnsureBelongsToCompany(this CashTransactionAggregate transaction, Guid companyId)
    {
        if (transaction.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CashTransaction", transaction.Id);
        }
    }

    public static void EnsureBelongsToCompany(this CashReconciliationAggregate reconciliation, Guid companyId)
    {
        if (reconciliation.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CashReconciliation", reconciliation.Id);
        }
    }

    public static void EnsureBelongsToCompany(this CashPeriodClosingAggregate closing, Guid companyId)
    {
        if (closing.CompanyId != companyId)
        {
            throw new EntityNotFoundException("CashPeriodClosing", closing.Id);
        }
    }
}
