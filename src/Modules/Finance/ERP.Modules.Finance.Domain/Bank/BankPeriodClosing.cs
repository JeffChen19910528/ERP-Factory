using ERP.Modules.Finance.Domain.Bank.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>
/// Aggregate Root. Company-owned, flat, one immutable record per (BankAccountId, FiscalPeriodId) pair
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 13, "Bank Closing"). Mirrors
/// CashPeriodClosing's own pattern exactly - a readiness-gate-only record, never rolls a balance forward
/// itself. Creation is a readiness gate the Application layer enforces before calling Create: a Completed
/// Bank Reconciliation must already cover the period's own end date, and no Draft/PendingApproval Bank
/// Transaction may remain for this Bank Account.
/// </summary>
public sealed class BankPeriodClosing : CompanyOwnedAggregateRoot<Guid>
{
    public Guid BankAccountId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public decimal ClosingBalance { get; private set; }

    private BankPeriodClosing()
    {
    }

    private BankPeriodClosing(Guid id, Guid tenantId, Guid companyId, Guid bankAccountId, Guid fiscalPeriodId, decimal closingBalance, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        BankAccountId = bankAccountId;
        FiscalPeriodId = fiscalPeriodId;
        ClosingBalance = closingBalance;
        MarkCreated(createdBy);
    }

    public static BankPeriodClosing Create(Guid tenantId, Guid companyId, Guid bankAccountId, Guid fiscalPeriodId, decimal closingBalance, Guid createdBy)
    {
        if (bankAccountId == Guid.Empty)
        {
            throw new DomainException("BANK_PERIOD_CLOSING_ACCOUNT_REQUIRED", "A Bank Account is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("BANK_PERIOD_CLOSING_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        var closing = new BankPeriodClosing(Guid.NewGuid(), tenantId, companyId, bankAccountId, fiscalPeriodId, closingBalance, createdBy);

        closing.RaiseDomainEvent(new BankPeriodClosed(closing.Id, bankAccountId, fiscalPeriodId, closingBalance));

        return closing;
    }
}
