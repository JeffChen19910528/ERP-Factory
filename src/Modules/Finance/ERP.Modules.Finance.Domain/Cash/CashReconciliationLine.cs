using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>Owned child entity of CashReconciliation - one candidate line per Posted, not-yet-reconciled Cash
/// Transaction as of the statement date (docs/specifications/usecases/finance/CashManagement.md, Business
/// Rule 7). SignedAmount is positive for an inflow (Receipt/TransferIn), negative for an outflow
/// (Payment/TransferOut/a debit-direction Adjustment) - resolved once by the Application layer from the
/// source Cash Transaction's own Type, never re-derived here. Cleared defaults false; the preparer ticks
/// off each line actually present on the bank/cash statement before Complete.</summary>
public sealed class CashReconciliationLine : Entity<Guid>
{
    public Guid CashReconciliationId { get; private set; }

    public Guid CashTransactionId { get; private set; }

    public decimal SignedAmount { get; private set; }

    public bool Cleared { get; private set; }

    private CashReconciliationLine()
    {
    }

    internal CashReconciliationLine(Guid cashReconciliationId, Guid cashTransactionId, decimal signedAmount)
        : base(Guid.NewGuid())
    {
        if (cashTransactionId == Guid.Empty)
        {
            throw new DomainException("CASH_RECONCILIATION_LINE_TRANSACTION_REQUIRED", "A Cash Transaction is required on every Reconciliation Line.");
        }

        CashReconciliationId = cashReconciliationId;
        CashTransactionId = cashTransactionId;
        SignedAmount = signedAmount;
        Cleared = false;
    }

    internal void Toggle() => Cleared = !Cleared;
}
