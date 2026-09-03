using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.JournalEntries.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.JournalEntries.Queries.GetJournalRegister;

/// <summary>The "journal book" view (docs/specifications/usecases/finance/Journal.md, Business Rule 4) -
/// every matching Journal Entry plus Debit/Credit/Count totals across the full filtered set, not one page.
/// AccountId matches if any Line on the entry references that Account. An inverted date range or a filter
/// matching zero entries returns an empty result, never an error (Edge Cases).</summary>
public sealed record GetJournalRegisterQuery(
    Guid CompanyId, Guid? FiscalPeriodId, DateOnly? DateFrom, DateOnly? DateTo, string? JournalType, string? Status, Guid? AccountId)
    : IQuery<JournalRegisterDto>;

public interface IJournalRegisterReadStore
{
    Task<JournalRegisterDto> GetAsync(GetJournalRegisterQuery query, CancellationToken cancellationToken = default);
}

public sealed class GetJournalRegisterQueryHandler(IJournalRegisterReadStore readStore) : IRequestHandler<GetJournalRegisterQuery, JournalRegisterDto>
{
    public Task<JournalRegisterDto> Handle(GetJournalRegisterQuery request, CancellationToken cancellationToken) =>
        readStore.GetAsync(request, cancellationToken);
}
