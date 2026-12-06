using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.InvoiceRequests.Dtos;
using ERP.Modules.Sales.Application.InvoiceRequests.Queries.SearchInvoiceRequests;
using Microsoft.EntityFrameworkCore;
using InvoiceRequestStatus = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequestStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class InvoiceRequestSearchReadStore(SalesDbContext dbContext) : IInvoiceRequestSearchReadStore
{
    public async Task<PagedResult<InvoiceRequestDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, Guid? customerId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.InvoiceRequests.AsNoTracking().Where(r => r.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<InvoiceRequestStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        if (customerId.HasValue)
        {
            query = query.Where(r => r.CustomerId == customerId.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(r => r.Code) : query.OrderBy(r => r.Code),
            _ => query.OrderByDescending(r => r.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var invoiceRequests = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = invoiceRequests.Select(r => new InvoiceRequestDto(
            r.Id, r.Code, r.SalesOrderId, r.ShipmentId, r.CustomerId, r.CurrencyId, r.Status.ToString(), r.WorkflowInstanceId, r.RequestedAmount,
            r.Lines.Select(l => new InvoiceRequestLineDto(l.Id, l.SalesOrderLineId, l.ProductId, l.Quantity, l.UnitPrice, l.LineAmount)).ToArray()
        )).ToList();

        return new PagedResult<InvoiceRequestDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
