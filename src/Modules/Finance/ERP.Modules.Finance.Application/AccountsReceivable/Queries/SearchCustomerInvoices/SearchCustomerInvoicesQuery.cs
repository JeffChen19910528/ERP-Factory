using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.AccountsReceivable.Queries.SearchCustomerInvoices;

public sealed record SearchCustomerInvoicesQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? CustomerId, string? Status, string? CollectionStatus)
    : IQuery<PagedResult<CustomerInvoiceDto>>;

public interface ICustomerInvoiceSearchReadStore
{
    Task<PagedResult<CustomerInvoiceDto>> SearchAsync(SearchCustomerInvoicesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchCustomerInvoicesQueryHandler(ICustomerInvoiceSearchReadStore readStore)
    : IRequestHandler<SearchCustomerInvoicesQuery, PagedResult<CustomerInvoiceDto>>
{
    public Task<PagedResult<CustomerInvoiceDto>> Handle(SearchCustomerInvoicesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
