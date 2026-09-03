using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Customer.Application.Customers.Dtos;
using MediatR;

namespace ERP.Modules.Customer.Application.Customers.Queries.SearchCustomers;

public sealed record SearchCustomersQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<CustomerDto>>;

public interface ICustomerSearchReadStore
{
    Task<PagedResult<CustomerDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchCustomersQueryHandler(ICustomerSearchReadStore readStore)
    : IRequestHandler<SearchCustomersQuery, PagedResult<CustomerDto>>
{
    public Task<PagedResult<CustomerDto>> Handle(SearchCustomersQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}
