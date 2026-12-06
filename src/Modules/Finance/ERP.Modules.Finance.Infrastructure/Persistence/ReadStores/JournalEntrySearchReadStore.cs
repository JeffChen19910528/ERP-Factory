using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using ERP.Modules.Finance.Application.JournalEntries.Mapping;
using ERP.Modules.Finance.Application.JournalEntries.Queries.SearchJournalEntries;
using Microsoft.EntityFrameworkCore;
using JournalEntryStatus = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryStatus;
using JournalEntryType = global::ERP.Modules.Finance.Domain.JournalEntries.JournalEntryType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class JournalEntrySearchReadStore(FinanceDbContext dbContext) : IJournalEntrySearchReadStore
{
    public async Task<PagedResult<JournalEntryDto>> SearchAsync(SearchJournalEntriesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var entries = dbContext.JournalEntries.AsNoTracking().Include(e => e.Lines).Where(e => e.CompanyId == query.CompanyId).AsQueryable();

        if (query.FiscalPeriodId.HasValue)
        {
            entries = entries.Where(e => e.FiscalPeriodId == query.FiscalPeriodId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<JournalEntryStatus>(query.Status, true, out var status))
        {
            entries = entries.Where(e => e.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.JournalType) && Enum.TryParse<JournalEntryType>(query.JournalType, true, out var journalType))
        {
            entries = entries.Where(e => e.JournalType == journalType);
        }

        var totalCount = await entries.LongCountAsync(cancellationToken);

        var materialized = await entries.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(e => e.CreatedAt);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(e => e.ToDto()).ToList();

        return new PagedResult<JournalEntryDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
