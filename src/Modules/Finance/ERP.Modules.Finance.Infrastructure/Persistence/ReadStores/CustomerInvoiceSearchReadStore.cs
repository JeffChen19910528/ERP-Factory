using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.AccountsReceivable.Dtos;
using ERP.Modules.Finance.Application.AccountsReceivable.Mapping;
using ERP.Modules.Finance.Application.AccountsReceivable.Queries.SearchCustomerInvoices;
using Microsoft.EntityFrameworkCore;
using CustomerInvoiceCollectionStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceCollectionStatus;
using CustomerInvoiceStatus = global::ERP.Modules.Finance.Domain.AccountsReceivable.CustomerInvoiceStatus;

namespace ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;

public sealed class CustomerInvoiceSearchReadStore(FinanceDbContext dbContext) : ICustomerInvoiceSearchReadStore
{
    public async Task<PagedResult<CustomerInvoiceDto>> SearchAsync(SearchCustomerInvoicesQuery query, CancellationToken cancellationToken = default)
    {
        var parameters = query.Parameters;
        var invoices = dbContext.CustomerInvoices.AsNoTracking().Include(i => i.Lines).Where(i => i.CompanyId == query.CompanyId).AsQueryable();

        if (query.CustomerId.HasValue)
        {
            invoices = invoices.Where(i => i.CustomerId == query.CustomerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query.Status) && Enum.TryParse<CustomerInvoiceStatus>(query.Status, true, out var status))
        {
            invoices = invoices.Where(i => i.Status == status);
        }

        var materialized = await invoices.ToListAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(query.CollectionStatus)
            && Enum.TryParse<CustomerInvoiceCollectionStatus>(query.CollectionStatus, true, out var collectionStatus))
        {
            materialized = materialized.Where(i => i.CollectionStatus == collectionStatus).ToList();
        }

        var totalCount = materialized.Count;
        var ordered = materialized.OrderByDescending(i => i.CreatedAt);
        var page = ordered.Skip((parameters.Page - 1) * parameters.PageSize).Take(parameters.PageSize).ToList();
        var items = page.Select(i => i.ToDto()).ToList();

        return new PagedResult<CustomerInvoiceDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
