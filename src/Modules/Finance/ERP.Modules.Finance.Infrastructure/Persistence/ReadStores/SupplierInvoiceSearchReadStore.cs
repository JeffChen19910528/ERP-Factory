using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsPayable.Dtos;
using ERP.Modules.Finance.Application.AccountsPayable.Mapping;
using ERP.Modules.Finance.Application.AccountsPayable.Queries.SearchSupplierInvoices;
using Microsoft.EntityFrameworkCore;
using SupplierInvoicePaymentStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoicePaymentStatus;
using SupplierInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsPayable.SupplierInvoiceStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class SupplierInvoiceSearchReadStore(FinanceDbContext dbContext) : ISupplierInvoiceSearchReadStore
{
    public async Task<PagedResult<SupplierInvoiceDto>> SearchAsync(SearchSupplierInvoicesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var invoices = dbContext.SupplierInvoices.AsNoTracking().Include(i => i.Lines).Where(i => i.CompanyId == query.CompanyId).AsQueryable();

        if (query.SupplierId.HasValue)
        {
            invoices = invoices.Where(i => i.SupplierId == query.SupplierId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<SupplierInvoiceStatus>(query.Status, true, out var status))
        {
            invoices = invoices.Where(i => i.Status == status);
        }

        var materialized = await invoices.ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.PaymentStatus) && Enum.TryParse<SupplierInvoicePaymentStatus>(query.PaymentStatus, true, out var paymentStatus))
        {
            materialized = materialized.Where(i => i.PaymentStatus == paymentStatus).ToList();
        }

        var totalCount = materialized.Count;
        var ordered = materialized.OrderByDescending(i => i.CreatedAt);
        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();
        var items = page.Select(i => i.ToDto()).ToList();

        return new PagedResult<SupplierInvoiceDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
