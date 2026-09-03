using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Supplier.Application.Suppliers.Dtos;
using MediatR;

namespace ERP.Modules.Supplier.Application.Suppliers.Queries.SearchSuppliers;

public sealed record SearchSuppliersQuery(Guid CompanyId, PagedQueryParameters Parameters) : IQuery<PagedResult<SupplierDto>>;

public interface ISupplierSearchReadStore
{
    Task<PagedResult<SupplierDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, CancellationToken cancellationToken = default);
}

public sealed class SearchSuppliersQueryHandler(ISupplierSearchReadStore readStore)
    : IRequestHandler<SearchSuppliersQuery, PagedResult<SupplierDto>>
{
    public Task<PagedResult<SupplierDto>> Handle(SearchSuppliersQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.CompanyId, request.Parameters, cancellationToken);
}
