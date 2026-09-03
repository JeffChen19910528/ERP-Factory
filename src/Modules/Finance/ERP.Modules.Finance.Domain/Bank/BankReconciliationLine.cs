using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.Bank;

/// <summary>Owned child entity of BankReconciliation - one line per Statement Line under reconciliation,
/// matched or not (docs/specifications/usecases/finance/BankManagement.md, Business Rule 9). Cleared defaults
/// false and only becomes true once BankTransactionId is populated (Auto/Manual/Adjustment match).</summary>
public sealed class BankReconciliationLine : Entity<Guid>
{
    public Guid BankReconciliationId { get; private set; }

    public Guid BankStatementLineId { get; private set; }

    public Guid? BankTransactionId { get; private set; }

    public BankReconciliationLineMatchType? MatchType { get; private set; }

    public bool Cleared { get; private set; }

    private BankReconciliationLine()
    {
    }

    internal BankReconciliationLine(Guid bankReconciliationId, Guid bankStatementLineId, Guid? bankTransactionId, BankReconciliationLineMatchType? matchType)
        : base(Guid.NewGuid())
    {
        if (bankStatementLineId == Guid.Empty)
        {
            throw new DomainException(
                "BANK_RECONCILIATION_LINE_STATEMENT_LINE_REQUIRED", "A Statement Line is required on every Reconciliation Line.");
        }

        BankReconciliationId = bankReconciliationId;
        BankStatementLineId = bankStatementLineId;
        BankTransactionId = bankTransactionId;
        MatchType = matchType;
        Cleared = bankTransactionId is not null;
    }

    internal void Match(Guid bankTransactionId, BankReconciliationLineMatchType matchType)
    {
        if (BankTransactionId is not null)
        {
            throw new BusinessRuleViolationException(
                "BANK_RECONCILIATION_LINE_ALREADY_MATCHED", "This Statement Line is already matched to a Bank Transaction.");
        }

        BankTransactionId = bankTransactionId;
        MatchType = matchType;
        Cleared = true;
    }
}
