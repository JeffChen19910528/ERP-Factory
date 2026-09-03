using ERP.SharedKernel.Exceptions;
using JournalEntryAggregate = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntry;

namespace ERP.Modules.Finance.Application.JournalEntries.Services;

public static class JournalEntryCompanyGuard
{
    public static void EnsureBelongsToCompany(this JournalEntryAggregate journalEntry, Guid companyId)
    {
        if (journalEntry.CompanyId != companyId)
        {
            throw new EntityNotFoundException("JournalEntry", journalEntry.Id);
        }
    }
}
