using ERP.Modules.Finance.Domain.Cash.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Cash;

/// <summary>
/// Aggregate Root. Company-owned, owns CashReconciliationLine children - header/owned-lines, mirrors
/// Voucher/VoucherLine's own shape (docs/specifications/usecases/finance/CashManagement.md). Reconciles one
/// Cash Account's own Posted, not-yet-reconciled Cash Transactions against an externally-supplied Statement
/// Balance as of one Statement Date (Business Rule 7). Complete asserts OpeningBalance + sum(cleared
/// SignedAmount) == StatementBalance within a 0.01 tolerance - the same tolerance Accounts Payable/
/// Receivable's own matching services already use - never force-balances.
/// </summary>
public sealed class CashReconciliation : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<CashReconciliationLine> _lines = [];

    private const decimal Tolerance = 0.01m;

    public Guid CashAccountId { get; private set; }

    public DateOnly StatementDate { get; private set; }

    public decimal OpeningBalance { get; private set; }

    public decimal StatementBalance { get; private set; }

    public ReconciliationStatus Status { get; private set; }

    public IReadOnlyCollection<CashReconciliationLine> Lines => _lines.AsReadOnly();

    public decimal ClearedBalance => OpeningBalance + _lines.Where(l => l.Cleared).Sum(l => l.SignedAmount);

    private CashReconciliation()
    {
    }

    private CashReconciliation(
        Guid id, Guid tenantId, Guid companyId, Guid cashAccountId, DateOnly statementDate, decimal openingBalance,
        decimal statementBalance, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        CashAccountId = cashAccountId;
        StatementDate = statementDate;
        OpeningBalance = openingBalance;
        StatementBalance = statementBalance;
        Status = ReconciliationStatus.Draft;
        MarkCreated(createdBy);
    }

    public static CashReconciliation Create(
        Guid tenantId, Guid companyId, Guid cashAccountId, DateOnly statementDate, decimal openingBalance, decimal statementBalance,
        IReadOnlyCollection<(Guid CashTransactionId, decimal SignedAmount)> candidateTransactions, Guid createdBy)
    {
        if (cashAccountId == Guid.Empty)
        {
            throw new DomainException("CASH_RECONCILIATION_ACCOUNT_REQUIRED", "A Cash Account is required.");
        }

        var reconciliation = new CashReconciliation(
            Guid.NewGuid(), tenantId, companyId, cashAccountId, statementDate, openingBalance, statementBalance, createdBy);

        foreach (var candidate in candidateTransactions)
        {
            reconciliation._lines.Add(new CashReconciliationLine(reconciliation.Id, candidate.CashTransactionId, candidate.SignedAmount));
        }

        reconciliation.RaiseDomainEvent(new CashReconciliationCreated(reconciliation.Id, tenantId, companyId, cashAccountId));

        return reconciliation;
    }

    public void ToggleLine(Guid cashTransactionId, Guid actorId)
    {
        if (Status != ReconciliationStatus.Draft)
        {
            throw new BusinessRuleViolationException("CASH_RECONCILIATION_INVALID_TRANSITION", "Only a Draft Cash Reconciliation can have its Lines toggled.");
        }

        var line = _lines.FirstOrDefault(l => l.CashTransactionId == cashTransactionId)
            ?? throw new EntityNotFoundException("CashReconciliationLine", cashTransactionId);

        line.Toggle();
        MarkUpdated(actorId);
    }

    /// <summary>Asserts the cleared lines reconcile to the Statement Balance, then transitions Draft ->
    /// Completed (Business Rule 7). The Application layer calls CashTransaction.MarkReconciled for every
    /// cleared Line's own CashTransactionId immediately after this succeeds - a cross-aggregate side effect
    /// this method itself never performs.</summary>
    public void Complete(Guid actorId)
    {
        if (Status != ReconciliationStatus.Draft)
        {
            throw new BusinessRuleViolationException("CASH_RECONCILIATION_INVALID_TRANSITION", "Only a Draft Cash Reconciliation can be Completed.");
        }

        if (Math.Abs(ClearedBalance - StatementBalance) > Tolerance)
        {
            throw new BusinessRuleViolationException(
                "CASH_RECONCILIATION_NOT_BALANCED",
                $"Cleared Balance ({ClearedBalance}) does not match Statement Balance ({StatementBalance}).");
        }

        Status = ReconciliationStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new CashReconciliationCompleted(Id, ClearedBalance));
    }

    public IReadOnlyList<Guid> ClearedTransactionIds() => [.. _lines.Where(l => l.Cleared).Select(l => l.CashTransactionId)];
}
