using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.AccountsPayable.Queries.SearchSupplierInvoices;

public sealed record SearchSupplierInvoicesQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? SupplierId, string? Status, string? PaymentStatus)
    : IQuery<PagedResult<SupplierInvoiceDto>>;

public interface ISupplierInvoiceSearchReadStore
{
    Task<PagedResult<SupplierInvoiceDto>> SearchAsync(SearchSupplierInvoicesQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchSupplierInvoicesQueryHandler(ISupplierInvoiceSearchReadStore readStore)
    : IRequestHandler<SearchSupplierInvoicesQuery, PagedResult<SupplierInvoiceDto>>
{
    public Task<PagedResult<SupplierInvoiceDto>> Handle(SearchSupplierInvoicesQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
