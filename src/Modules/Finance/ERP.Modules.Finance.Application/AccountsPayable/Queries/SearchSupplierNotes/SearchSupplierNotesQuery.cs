using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.AccountsPayable.Queries.SearchSupplierNotes;

public sealed record SearchSupplierNotesQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? SupplierInvoiceId, string? NoteType, string? Status)
    : IQuery<PagedResult<SupplierNoteDto>>;

public interface ISupplierNoteSearchReadStore
{
    Task<PagedResult<SupplierNoteDto>> SearchAsync(SearchSupplierNotesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchSupplierNotesQueryHandler(ISupplierNoteSearchReadStore readStore)
    : IRequestHandler<SearchSupplierNotesQuery, PagedResult<SupplierNoteDto>>
{
    public Task<PagedResult<SupplierNoteDto>> Handle(SearchSupplierNotesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
