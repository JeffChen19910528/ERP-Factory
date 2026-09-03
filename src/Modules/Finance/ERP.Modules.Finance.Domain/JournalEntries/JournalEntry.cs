using ERP.Modules.Finance.Domain.JournalEntries.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.JournalEntries;

/// <summary>
/// Aggregate Root. Company-owned, owns JournalEntryLine children - header/owned-lines, mirrors PickList's own
/// shape (docs/specifications/usecases/finance/GeneralLedger.md, "Aggregate shapes"). Create requires at
/// least 2 Lines, each Line exactly one of DebitAmount/CreditAmount positive, and the entry must balance
/// (Business Rule 5) - the fundamental double-entry invariant, checked at Create, not deferred to Post.
/// FiscalPeriodId and every Line's AccountId are immutable after Create (Constraints). Account existence/
/// IsPostingAllowed/Active validation, the FiscalPeriod.Status == Open check (both at Create and re-checked
/// at Post), and every LedgerBalance mutation are the Application layer's own responsibility (all require a
/// repository this aggregate never touches).
/// </summary>
public sealed class JournalEntry : CompanyOwnedAggregateRoot<Guid>
{
    private readonly List<JournalEntryLine> _lines = [];

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly PostingDate { get; private set; }

    public string Description { get; private set; } = null!;

    public string? SourceReferenceType { get; private set; }

    public Guid? SourceReferenceId { get; private set; }

    public JournalEntryStatus Status { get; private set; }

    public JournalEntryType JournalType { get; private set; }

    public IReadOnlyCollection<JournalEntryLine> Lines => _lines.AsReadOnly();

    public decimal TotalDebit => _lines.Sum(l => l.DebitAmount);

    public decimal TotalCredit => _lines.Sum(l => l.CreditAmount);

    private JournalEntry()
    {
    }

    private JournalEntry(
        Guid id, Guid tenantId, Guid companyId, Guid fiscalPeriodId, DateOnly postingDate, string description,
        string? sourceReferenceType, Guid? sourceReferenceId, JournalEntryType journalType, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        FiscalPeriodId = fiscalPeriodId;
        PostingDate = postingDate;
        Description = description;
        SourceReferenceType = sourceReferenceType;
        SourceReferenceId = sourceReferenceId;
        Status = JournalEntryStatus.Draft;
        JournalType = journalType;
        MarkCreated(createdBy);
    }

    public static JournalEntry Create(
        Guid tenantId, Guid companyId, Guid fiscalPeriodId, DateOnly postingDate, string description,
        string? sourceReferenceType, Guid? sourceReferenceId, IReadOnlyCollection<JournalEntryLineInput> lines, Guid createdBy,
        JournalEntryType journalType = JournalEntryType.General)
    {
        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("JOURNAL_ENTRY_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (string.IsNullOrWhiteSpace(description))
        {
            throw new DomainException("JOURNAL_ENTRY_DESCRIPTION_REQUIRED", "A Description is required.");
        }

        if (lines.Count < 2)
        {
            throw new BusinessRuleViolationException("JOURNAL_ENTRY_MINIMUM_LINES", "A Journal Entry requires at least 2 Lines.");
        }

        if (journalType == JournalEntryType.Reversal)
        {
            throw new BusinessRuleViolationException(
                "JOURNAL_ENTRY_TYPE_REVERSAL_RESERVED", "Journal Type 'Reversal' is system-reserved and cannot be assigned directly.");
        }

        var entry = new JournalEntry(
            Guid.NewGuid(), tenantId, companyId, fiscalPeriodId, postingDate, description.Trim(), sourceReferenceType?.Trim(),
            sourceReferenceId, journalType, createdBy);

        foreach (var line in lines)
        {
            entry._lines.Add(new JournalEntryLine(entry.Id, line.AccountId, line.DebitAmount, line.CreditAmount, line.CurrencyId, line.Description));
        }

        if (entry.TotalDebit != entry.TotalCredit)
        {
            throw new BusinessRuleViolationException(
                "JOURNAL_ENTRY_NOT_BALANCED", $"Total Debit ({entry.TotalDebit}) must equal Total Credit ({entry.TotalCredit}).");
        }

        entry.RaiseDomainEvent(new JournalEntryCreated(entry.Id, tenantId, companyId, fiscalPeriodId, entry.TotalDebit));

        return entry;
    }

    /// <summary>Requires Status == Draft (the FiscalPeriod.Status == Open re-check is the Application
    /// layer's own responsibility, per Business Rule 6). LedgerBalance mutation happens in the same
    /// Application-layer handler, not here.</summary>
    public void Post(Guid actorId)
    {
        if (Status != JournalEntryStatus.Draft)
        {
            throw new BusinessRuleViolationException("JOURNAL_ENTRY_INVALID_TRANSITION", "Only a Draft Journal Entry can be Posted.");
        }

        Status = JournalEntryStatus.Posted;
        MarkUpdated(actorId);
        RaiseDomainEvent(new JournalEntryPosted(Id, FiscalPeriodId));
    }

    /// <summary>Builds a new, separate reversing JournalEntry (Draft, every Line's Debit/Credit swapped,
    /// SourceReferenceType = "Finance.JournalEntry" pointing back at this entry) - the Application layer
    /// posts it through the exact same Create/Post command path a manual entry would use, then calls
    /// MarkReversed on this instance (Business Rule 6). Requires Status == Posted; never mutates this
    /// entry's own Lines.</summary>
    public JournalEntry CreateReversal(Guid fiscalPeriodId, DateOnly postingDate, Guid createdBy)
    {
        if (Status != JournalEntryStatus.Posted)
        {
            throw new BusinessRuleViolationException("JOURNAL_ENTRY_INVALID_TRANSITION", "Only a Posted Journal Entry can be Reversed.");
        }

        var reversal = new JournalEntry(
            Guid.NewGuid(), TenantId, CompanyId, fiscalPeriodId, postingDate, $"Reversal of {Description}", "Finance.JournalEntry", Id,
            JournalEntryType.Reversal, createdBy);

        foreach (var line in _lines)
        {
            reversal._lines.Add(line.ToSwapped(reversal.Id));
        }

        reversal.RaiseDomainEvent(new JournalEntryCreated(reversal.Id, TenantId, CompanyId, fiscalPeriodId, reversal.TotalDebit));

        return reversal;
    }

    /// <summary>Marks this original entry Reversed, once its own reversing entry has already been created and
    /// Posted (Business Rule 6) - never mutates or deletes the original entry's own Lines, mirroring "never
    /// hard-delete business data".</summary>
    public void MarkReversed(Guid reversingJournalEntryId, Guid actorId)
    {
        if (Status != JournalEntryStatus.Posted)
        {
            throw new BusinessRuleViolationException("JOURNAL_ENTRY_INVALID_TRANSITION", "Only a Posted Journal Entry can be marked Reversed.");
        }

        Status = JournalEntryStatus.Reversed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new JournalEntryReversed(Id, reversingJournalEntryId));
    }
}

public sealed record JournalEntryLineInput(Guid AccountId, decimal DebitAmount, decimal CreditAmount, Guid? CurrencyId, string? Description);
