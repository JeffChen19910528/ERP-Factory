using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.InvoiceRequests.Dtos;
using MediatR;

namespace ERP.Modules.Sales.Application.InvoiceRequests.Queries.SearchInvoiceRequests;

public sealed record SearchInvoiceRequestsQuery(Guid CompanyId, PagedQueryParameters Parameters, string? Status, Guid? CustomerId) : IQuery<PagedResult<InvoiceRequestDto>>;

public interface IInvoiceRequestSearchReadStore
{
    Task<PagedResult<InvoiceRequestDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, string? status, Guid? customerId, CancellationToken cancellationToken = default);
}

public sealed class SearchInvoiceRequestsQueryHandler(IInvoiceRequestSearchReadStore readStore)
    : IRequestHandler<SearchInvoiceRequestsQuery, PagedResult<InvoiceRequestDto>>
{
    public Task<PagedResult<InvoiceRequestDto>> Handle(SearchInvoiceRequestsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, request.Status, request.CustomerId, cancellationToken);
}
