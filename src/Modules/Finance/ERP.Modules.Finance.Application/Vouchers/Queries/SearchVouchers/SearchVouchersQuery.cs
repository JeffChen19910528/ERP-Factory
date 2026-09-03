using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using MediatR;

namespace ERP.Modules.Finance.Application.Vouchers.Queries.SearchVouchers;

public sealed record SearchVouchersQuery(
    Guid CompanyId, PagedQueryParameters Parameters, Guid? FiscalPeriodId, string? VoucherType, string? Status)
    : IQuery<PagedResult<VoucherDto>>;

public interface IVoucherSearchReadStore
{
    Task<PagedResult<VoucherDto>> SearchAsync(SearchVouchersQuery query, CancellationToken cancellationToken = default);
}

public sealed class SearchVouchersQueryHandler(IVoucherSearchReadStore readStore) : IRequestHandler<SearchVouchersQuery, PagedResult<VoucherDto>>
{
    public Task<PagedResult<VoucherDto>> Handle(SearchVouchersQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request, cancellationToken);
}
