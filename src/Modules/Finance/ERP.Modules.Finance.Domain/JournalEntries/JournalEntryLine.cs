using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.JournalEntries;

/// <summary>
/// Owned child entity of JournalEntry - exactly one of DebitAmount/CreditAmount is positive, never both,
/// never neither (Business Rule 5, docs/specifications/usecases/finance/GeneralLedger.md,
/// JOURNAL_LINE_MUST_BE_DEBIT_OR_CREDIT). AccountId is immutable after Create (Constraints) - correcting it
/// is Reverse-and-recreate, never edit-in-place. Account existence/IsPostingAllowed/Active validation is the
/// Application layer's own responsibility (it alone can query IAccountRepository).
/// </summary>
public sealed class JournalEntryLine : Entity<Guid>
{
    public Guid JournalEntryId { get; private set; }

    public Guid AccountId { get; private set; }

    public decimal DebitAmount { get; private set; }

    public decimal CreditAmount { get; private set; }

    public Guid? CurrencyId { get; private set; }

    public string? Description { get; private set; }

    private JournalEntryLine()
    {
    }

    internal JournalEntryLine(
        Guid journalEntryId, Guid accountId, decimal debitAmount, decimal creditAmount, Guid? currencyId, string? description)
        : base(Guid.NewGuid())
    {
        if (accountId == Guid.Empty)
        {
            throw new DomainException("JOURNAL_LINE_ACCOUNT_REQUIRED", "An Account is required on every Journal Entry Line.");
        }

        var isDebit = debitAmount > 0;
        var isCredit = creditAmount > 0;

        if (isDebit == isCredit)
        {
            throw new BusinessRuleViolationException(
                "JOURNAL_LINE_MUST_BE_DEBIT_OR_CREDIT", "Exactly one of Debit Amount or Credit Amount must be positive on a Journal Entry Line.");
        }

        if (debitAmount < 0 || creditAmount < 0)
        {
            throw new DomainException("JOURNAL_LINE_AMOUNT_INVALID", "Debit Amount and Credit Amount cannot be negative.");
        }

        JournalEntryId = journalEntryId;
        AccountId = accountId;
        DebitAmount = debitAmount;
        CreditAmount = creditAmount;
        CurrencyId = currencyId;
        Description = description?.Trim();
    }

    /// <summary>Used only by JournalEntry.Reverse to build the new reversing entry's own Lines - swaps
    /// Debit/Credit exactly (Business Rule 6).</summary>
    internal JournalEntryLine ToSwapped(Guid newJournalEntryId) =>
        new(newJournalEntryId, AccountId, CreditAmount, DebitAmount, CurrencyId, Description);
}
