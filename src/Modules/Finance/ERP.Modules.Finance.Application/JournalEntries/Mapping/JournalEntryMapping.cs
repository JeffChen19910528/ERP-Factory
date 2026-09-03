using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using JournalEntryAggregate = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntry;

namespace ERP.Modules.Finance.Application.JournalEntries.Mapping;

public static class JournalEntryMapping
{
    public static JournalEntryDto ToDto(this JournalEntryAggregate entry) =>
        new(
            entry.Id, entry.FiscalPeriodId, entry.PostingDate, entry.Description, entry.SourceReferenceType, entry.SourceReferenceId,
            entry.Status.ToString(), entry.JournalType.ToString(), entry.TotalDebit, entry.TotalCredit,
            entry.Lines.Select(l => new JournalEntryLineDto(l.Id, l.AccountId, l.DebitAmount, l.CreditAmount, l.CurrencyId, l.Description)).ToList());
}
