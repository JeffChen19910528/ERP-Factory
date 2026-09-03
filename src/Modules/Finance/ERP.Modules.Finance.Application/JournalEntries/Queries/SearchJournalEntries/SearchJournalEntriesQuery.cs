using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.JournalEntries.Queries.SearchJournalEntries;

public sealed record SearchJournalEntriesQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? FiscalPeriodId, string? Status, string? JournalType = null)
    : IQuery<PagedResult<JournalEntryDto>>;

public interface IJournalEntrySearchReadStore
{
    Task<PagedResult<JournalEntryDto>> SearchAsync(SearchJournalEntriesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchJournalEntriesQueryHandler(IJournalEntrySearchReadStore readStore)
    : IRequestHandler<SearchJournalEntriesQuery, PagedResult<JournalEntryDto>>
{
    public Task<PagedResult<JournalEntryDto>> Handle(SearchJournalEntriesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
