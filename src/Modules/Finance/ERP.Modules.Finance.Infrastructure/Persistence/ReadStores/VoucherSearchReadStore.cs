using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Vouchers.Dtos;
using ERP.Modules.Finance.Application.Vouchers.Mapping;
using ERP.Modules.Finance.Application.Vouchers.Queries.SearchVouchers;
using Microsoft.EntityFrameworkCore;
using VoucherStatus = global::ERP.Modules.Finance.Domain.Vouchers.VoucherStatus;
using VoucherType = global::ERP.Modules.Finance.Domain.Vouchers.VoucherType;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class VoucherSearchReadStore(FinanceDbContext dbContext) : IVoucherSearchReadStore
{
    public async Task<PagedResult<VoucherDto>> SearchAsync(SearchVouchersQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var vouchers = dbContext.Vouchers.AsNoTracking().Include(v => v.Lines).Where(v => v.CompanyId == query.CompanyId).AsQueryable();

        if (query.FiscalPeriodId.HasValue)
        {
            vouchers = vouchers.Where(v => v.FiscalPeriodId == query.FiscalPeriodId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.VoucherType) && Enum.TryParse<VoucherType>(query.VoucherType, true, out var voucherType))
        {
            vouchers = vouchers.Where(v => v.VoucherType == voucherType);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<VoucherStatus>(query.Status, true, out var status))
        {
            vouchers = vouchers.Where(v => v.Status == status);
        }

        var totalCount = await vouchers.LongCountAsync(cancellationToken);

        var materialized = await vouchers.ToListAsync(cancellationToken);
        var ordered = materialized.OrderByDescending(v => v.CreatedAt);

        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();

        var items = page.Select(v => v.ToDto()).ToList();

        return new PagedResult<VoucherDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
