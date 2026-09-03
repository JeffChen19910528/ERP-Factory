using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Queries.SearchCustomerNotes;

public sealed record SearchCustomerNotesQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? CustomerInvoiceId, string? NoteType, string? Status)
    : IQuery<PagedResult<CustomerNoteDto>>;

public interface ICustomerNoteSearchReadStore
{
    Task<PagedResult<CustomerNoteDto>> SearchAsync(SearchCustomerNotesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchCustomerNotesQueryHandler(ICustomerNoteSearchReadStore readStore)
    : IRequestHandler<SearchCustomerNotesQuery, PagedResult<CustomerNoteDto>>
{
    public Task<PagedResult<CustomerNoteDto>> Handle(SearchCustomerNotesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
