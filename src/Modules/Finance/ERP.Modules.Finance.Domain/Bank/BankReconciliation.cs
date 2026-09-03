using ERP.Modules.Finance.Domain.Bank.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>One Statement Line's own candidate data for auto-matching (docs/specifications/usecases/finance/
/// BankManagement.md, Business Rule 9) - only Unmatched lines of the Statement being reconciled are ever
/// passed in.</summary>
public readonly record struct BankStatementLineMatchCandidate(Guid BankStatementLineId, DateOnly LineDate, decimal Amount, string? ExternalReference);

/// <summary>One Posted, not-yet-reconciled Bank Transaction's own candidate data for auto-matching.</summary>
public readonly record struct BankTransactionMatchCandidate(Guid BankTransactionId, DateOnly TransactionDate, decimal SignedAmount, string TransactionNumber);

/// <summary>
/// Aggregate Root. Company-owned, owns BankReconciliationLine children - header/owned-lines
/// (docs/specifications/usecases/finance/BankManagement.md, Business Rule 9). Reconciles one Bank Account's
/// own imported BankStatement against its Posted, not-yet-reconciled Bank Transactions. Create runs a pure,
/// deterministic auto-match: a Statement Line auto-matches a Transaction when Amount and LineDate (within a
/// fixed +/-3 day tolerance) agree, and either ExternalReference equals the Transaction's own
/// TransactionNumber or - absent a reference - it is the unique remaining amount+date candidate; an
/// ambiguous multi-candidate match is left Unmatched rather than guessed (never auto-guessed, Edge Cases).
/// Complete asserts OpeningBalance + sum(cleared matched Transaction SignedAmount) == StatementBalance within
/// a 0.01 tolerance - identical tolerance to CashReconciliation.Complete.
/// </summary>
public sealed class BankReconciliation : CompanyOwnedAggregateRoot<Guid>
{
    private const decimal Tolerance = 0.01m;

    private const int DayToleranceDefault = 3;

    private readonly List<BankReconciliationLine> _lines = [];

    public Guid BankAccountId { get; private set; }

    public Guid StatementId { get; private set; }

    public decimal OpeningBalance { get; private set; }

    public decimal StatementBalance { get; private set; }

    public BankReconciliationStatus Status { get; private set; }

    public IReadOnlyCollection<BankReconciliationLine> Lines => _lines.AsReadOnly();

    private BankReconciliation()
    {
    }

    private BankReconciliation(
        Guid id, Guid tenantId, Guid companyId, Guid bankAccountId, Guid statementId, decimal openingBalance, decimal statementBalance,
        Guid createdBy)
        : base(id, tenantId, companyId)
    {
        BankAccountId = bankAccountId;
        StatementId = statementId;
        OpeningBalance = openingBalance;
        StatementBalance = statementBalance;
        Status = BankReconciliationStatus.Draft;
        MarkCreated(createdBy);
    }

    public static BankReconciliation Create(
        Guid tenantId, Guid companyId, Guid bankAccountId, Guid statementId, decimal openingBalance, decimal statementBalance,
        IReadOnlyCollection<BankStatementLineMatchCandidate> statementLines,
        IReadOnlyCollection<BankTransactionMatchCandidate> candidateTransactions, Guid createdBy, int dayTolerance = DayToleranceDefault)
    {
        if (bankAccountId == Guid.Empty)
        {
            throw new DomainException("BANK_RECONCILIATION_ACCOUNT_REQUIRED", "A Bank Account is required.");
        }

        if (statementId == Guid.Empty)
        {
            throw new DomainException("BANK_RECONCILIATION_STATEMENT_REQUIRED", "A Bank Statement is required.");
        }

        var reconciliation = new BankReconciliation(
            Guid.NewGuid(), tenantId, companyId, bankAccountId, statementId, openingBalance, statementBalance, createdBy);

        var remainingTransactions = candidateTransactions.ToList();

        foreach (var line in statementLines)
        {
            var candidates = remainingTransactions
                .Where(t => t.SignedAmount == line.Amount && Math.Abs(t.TransactionDate.DayNumber - line.LineDate.DayNumber) <= dayTolerance)
                .ToList();

            BankTransactionMatchCandidate? matched = null;

            if (!string.IsNullOrWhiteSpace(line.ExternalReference))
            {
                var byReference = candidates.FirstOrDefault(t => t.TransactionNumber == line.ExternalReference);
                if (!byReference.Equals(default(BankTransactionMatchCandidate)))
                {
                    matched = byReference;
                }
            }

            if (matched is null && candidates.Count == 1)
            {
                matched = candidates[0];
            }

            if (matched is not null)
            {
                remainingTransactions.Remove(matched.Value);
                reconciliation._lines.Add(
                    new BankReconciliationLine(reconciliation.Id, line.BankStatementLineId, matched.Value.BankTransactionId, BankReconciliationLineMatchType.Auto));
            }
            else
            {
                reconciliation._lines.Add(new BankReconciliationLine(reconciliation.Id, line.BankStatementLineId, null, null));
            }
        }

        reconciliation.RaiseDomainEvent(new BankReconciliationCreated(reconciliation.Id, tenantId, companyId, bankAccountId));

        return reconciliation;
    }

    /// <summary>Manually pairs a still-Unmatched Statement Line to a specific Posted Bank Transaction
    /// (Business Rule 9, Draft only).</summary>
    public void MatchLine(Guid bankStatementLineId, Guid bankTransactionId, Guid actorId)
    {
        EnsureDraft();

        var line = _lines.FirstOrDefault(l => l.BankStatementLineId == bankStatementLineId)
            ?? throw new EntityNotFoundException("BankReconciliationLine", bankStatementLineId);

        line.Match(bankTransactionId, BankReconciliationLineMatchType.Manual);
        MarkUpdated(actorId);
    }

    /// <summary>Links a newly created, Posted adjustment Bank Transaction to a still-Unmatched Statement
    /// Line (Business Rule 10, Draft only) - the one path where a Reconciliation causes a new Bank
    /// Transaction to exist, still only ever created by the Application layer via BankPostingService.</summary>
    public void AttachAdjustment(Guid bankStatementLineId, Guid bankTransactionId, Guid actorId)
    {
        EnsureDraft();

        var line = _lines.FirstOrDefault(l => l.BankStatementLineId == bankStatementLineId)
            ?? throw new EntityNotFoundException("BankReconciliationLine", bankStatementLineId);

        line.Match(bankTransactionId, BankReconciliationLineMatchType.Adjustment);
        MarkUpdated(actorId);
    }

    /// <summary>Asserts OpeningBalance + sum(cleared Lines' matched Transaction SignedAmount) matches
    /// StatementBalance within tolerance, then transitions Draft -> Completed (Business Rule 11).
    /// transactionSignedAmounts must contain an entry for every cleared Line's own BankTransactionId - the
    /// Application layer supplies this lookup since only it has repository access to each Bank Transaction's
    /// own SignedAmount.</summary>
    public void Complete(IReadOnlyDictionary<Guid, decimal> transactionSignedAmounts, Guid actorId)
    {
        EnsureDraft();

        var clearedBalance = OpeningBalance + _lines
            .Where(l => l.Cleared && l.BankTransactionId is not null)
            .Sum(l => transactionSignedAmounts.TryGetValue(l.BankTransactionId!.Value, out var amount) ? amount : 0m);

        if (Math.Abs(clearedBalance - StatementBalance) > Tolerance)
        {
            throw new BusinessRuleViolationException(
                "BANK_RECONCILIATION_NOT_BALANCED",
                $"Cleared Balance ({clearedBalance}) does not match Statement Balance ({StatementBalance}).");
        }

        Status = BankReconciliationStatus.Completed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new BankReconciliationCompleted(Id, clearedBalance));
    }

    public IReadOnlyList<(Guid BankTransactionId, Guid BankStatementLineId)> ClearedMatches() =>
        [.. _lines.Where(l => l.Cleared && l.BankTransactionId is not null).Select(l => (l.BankTransactionId!.Value, l.BankStatementLineId))];

    private void EnsureDraft()
    {
        if (Status != BankReconciliationStatus.Draft)
        {
            throw new BusinessRuleViolationException("BANK_RECONCILIATION_INVALID_TRANSITION", "Only a Draft Bank Reconciliation can be modified.");
        }
    }
}
