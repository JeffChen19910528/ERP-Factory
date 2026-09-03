using ERP.Modules.Finance.Domain.Cash.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>
/// Aggregate Root. Company-owned, flat, one immutable record per (CashAccountId, FiscalPeriodId) pair
/// (docs/specifications/usecases/finance/CashManagement.md, "Cash Closing"). A readiness-gate-only record -
/// mirrors FiscalYear's own PrepareFiscalYearClosingCommand pattern exactly, never rolls a balance forward
/// itself. Its mere existence for a given (CashAccountId, FiscalPeriodId) is the lock: the Application layer
/// rejects any new Cash Transaction dated inside an already-Closed period for that Cash Account. Creation is
/// a readiness gate the Application layer enforces before calling Create: a Completed Cash Reconciliation
/// must already cover the period's own end date, and no Draft/PendingApproval Cash Transaction may remain
/// for this Cash Account.
/// </summary>
public sealed class CashPeriodClosing : CompanyOwnedAggregateRoot<Guid>
{
    public Guid CashAccountId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public decimal ClosingBalance { get; private set; }

    private CashPeriodClosing()
    {
    }

    private CashPeriodClosing(Guid id, Guid tenantId, Guid companyId, Guid cashAccountId, Guid fiscalPeriodId, decimal closingBalance, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        CashAccountId = cashAccountId;
        FiscalPeriodId = fiscalPeriodId;
        ClosingBalance = closingBalance;
        MarkCreated(createdBy);
    }

    public static CashPeriodClosing Create(Guid tenantId, Guid companyId, Guid cashAccountId, Guid fiscalPeriodId, decimal closingBalance, Guid createdBy)
    {
        if (cashAccountId == Guid.Empty)
        {
            throw new DomainException("CASH_PERIOD_CLOSING_ACCOUNT_REQUIRED", "A Cash Account is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("CASH_PERIOD_CLOSING_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        var closing = new CashPeriodClosing(Guid.NewGuid(), tenantId, companyId, cashAccountId, fiscalPeriodId, closingBalance, createdBy);

        closing.RaiseDomainEvent(new CashPeriodClosed(closing.Id, cashAccountId, fiscalPeriodId, closingBalance));

        return closing;
    }
}
