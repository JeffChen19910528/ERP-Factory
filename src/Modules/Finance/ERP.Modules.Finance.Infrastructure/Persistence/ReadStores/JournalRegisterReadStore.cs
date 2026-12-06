using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalRegister;
using Microsoft.EntityFrameworkCore;
using JournalEntryStatus = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryStatus;
using JournalEntryType = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

/// <summary>The Journal Register (docs/specifications/usecases/finance/Journal.md, Business Rule 4) - a
/// second, total-bearing read-model over the same JournalEntry/JournalEntryLine tables SearchJournalEntries
/// already reads. An inverted date range or a filter matching zero entries returns an empty result, never an
/// error (Edge Cases).</summary>
public sealed class JournalRegisterReadStore(FinanceDbContext dbContext) : IJournalRegisterReadStore
{
    public async Task<JournalRegisterDto> GetAsync(GetJournalRegisterQuery query, CancellationToken cancellationToken = default)
    {
        var entries = dbContext.JournalEntries.AsNoTracking().Include(e => e.Lines).Where(e => e.CompanyId == query.CompanyId).AsQueryable();

        if (query.FiscalPeriodId.HasValue)
        {
            entries = entries.Where(e => e.FiscalPeriodId == query.FiscalPeriodId.Value);
        }

        if (query.DateFrom.HasValue)
        {
            entries = entries.Where(e => e.PostingDate >= query.DateFrom.Value);
        }

        if (query.DateTo.HasValue)
        {
            entries = entries.Where(e => e.PostingDate <= query.DateTo.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<JournalEntryStatus>(query.Status, true, out var status))
        {
            entries = entries.Where(e => e.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.JournalType) && Enum.TryParse<JournalEntryType>(query.JournalType, true, out var journalType))
        {
            entries = entries.Where(e => e.JournalType == journalType);
        }

        if (query.AccountId.HasValue)
        {
            entries = entries.Where(e => e.Lines.Any(l => l.AccountId == query.AccountId.Value));
        }

        var materialized = await entries.ToListAsync(cancellationToken);

        var rows = materialized
            .OrderByDescending(e => e.PostingDate)
            .Select(e => new JournalRegisterRowDto(
                e.Id, e.FiscalPeriodId, e.PostingDate, e.Description, e.JournalType.ToString(), e.Status.ToString(), e.TotalDebit, e.TotalCredit))
            .ToList();

        return new JournalRegisterDto(rows, rows.Sum(r => r.TotalDebit), rows.Sum(r => r.TotalCredit), rows.Count);
    }
}
