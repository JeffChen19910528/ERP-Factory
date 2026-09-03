using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.LedgerBalances.Events;
using ERP.SharedKernel.Domain;

namespace ERP.Modules.Finance.Domain.LedgerBalances;

/// <summary>
/// Aggregate Root. Company-owned, flat, one row per (AccountId, FiscalPeriodId), created on first touch
/// (Business Rule 7, docs/specifications/usecases/finance/GeneralLedger.md). The one aggregate this feature
/// maintains incrementally rather than computing on demand - a deliberate divergence from this platform's own
/// "computed read, never stored state" convention, since a General Ledger's own balance is genuinely too
/// expensive to replay from full history on every read. Mutated only by PostJournalEntryCommandHandler,
/// through Finance's own commands, never a bypass (Business Rule 13).
/// </summary>
public sealed class LedgerBalance : CompanyOwnedAggregateRoot<Guid>
{
    public Guid AccountId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    /// <summary>Signed, in the Account's own natural direction - carried from the prior period's own
    /// ClosingBalance, or 0 for an Account's first-ever period.</summary>
    public decimal OpeningBalance { get; private set; }

    /// <summary>Always a non-negative raw sum, never netted before storage.</summary>
    public decimal PeriodDebitTotal { get; private set; }

    /// <summary>Always a non-negative raw sum, never netted before storage.</summary>
    public decimal PeriodCreditTotal { get; private set; }

    public decimal ClosingBalance { get; private set; }

    private LedgerBalance()
    {
    }

    private LedgerBalance(Guid id, Guid tenantId, Guid companyId, Guid accountId, Guid fiscalPeriodId, decimal openingBalance, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        AccountId = accountId;
        FiscalPeriodId = fiscalPeriodId;
        OpeningBalance = openingBalance;
        PeriodDebitTotal = 0;
        PeriodCreditTotal = 0;
        ClosingBalance = openingBalance;
        MarkCreated(createdBy);
    }

    public static LedgerBalance CreateForFirstTouch(
        Guid tenantId, Guid companyId, Guid accountId, Guid fiscalPeriodId, decimal openingBalance, Guid createdBy) =>
        new(Guid.NewGuid(), tenantId, companyId, accountId, fiscalPeriodId, openingBalance, createdBy);

    /// <summary>Adds this posting's own Debit/Credit to the running raw totals and recomputes ClosingBalance
    /// from the posting Account's own AccountGroup: Opening + Debit - Credit for Asset/Expense; Opening +
    /// Credit - Debit for Liability/Equity/Revenue - the classic normal-balance convention (Business Rule
    /// 7).</summary>
    public void ApplyPosting(decimal debitAmount, decimal creditAmount, AccountGroup accountGroup, Guid actorId)
    {
        PeriodDebitTotal += debitAmount;
        PeriodCreditTotal += creditAmount;

        ClosingBalance = accountGroup switch
        {
            AccountGroup.Asset or AccountGroup.Expense => OpeningBalance + PeriodDebitTotal - PeriodCreditTotal,
            _ => OpeningBalance + PeriodCreditTotal - PeriodDebitTotal
        };

        MarkUpdated(actorId);
        RaiseDomainEvent(new LedgerBalanceUpdated(Id, TenantId, CompanyId, AccountId, FiscalPeriodId, ClosingBalance));
    }
}
