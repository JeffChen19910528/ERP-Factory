using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.SupplierQuotations.Dtos;
using ERP.Modules.Purchase.Application.SupplierQuotations.Queries.SearchSupplierQuotations;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.ReadStores;

public sealed class SupplierQuotationSearchReadStore(PurchaseDbContext dbContext) : ISupplierQuotationSearchReadStore
{
    public async Task<PagedResult<SupplierQuotationDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, Guid? rfqId, Guid? supplierId, CancellationToken cancellationToken = default)
    {
        var query = dbContext.SupplierQuotations.AsNoTracking().Include(q => q.Lines).Where(q => q.CompanyId == companyId).AsQueryable();

        if (rfqId.HasValue)
        {
            query = query.Where(q => q.RfqId == rfqId.Value);
        }

        if (supplierId.HasValue)
        {
            query = query.Where(q => q.SupplierId == supplierId.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(q => q.Code.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(q => q.Code) : query.OrderBy(q => q.Code),
            "validUntil" => parameters.Descending ? query.OrderByDescending(q => q.ValidUntil) : query.OrderBy(q => q.ValidUntil),
            _ => query.OrderByDescending(q => q.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var quotations = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var items = quotations.Select(q => new SupplierQuotationDto(
            q.Id, q.Code, q.RfqId, q.SupplierId, q.PreviousSupplierQuotationId, q.CurrencyId, q.ExchangeRate,
            q.ValidUntil, q.DeliveryLeadTimeDays, q.Incoterms, q.PaymentTerms, q.Remark,
            SupplierQuotationEffectiveStatusCalculator.Compute(q.Status, q.ValidUntil, today).ToString(),
            q.WorkflowInstanceId,
            q.Lines.Select(l => new SupplierQuotationLineDto(l.Id, l.ProductId, l.Quantity, l.UnitPrice, l.DiscountPercentage, l.TaxProfileId, l.LineTotal)).ToArray()
        )).ToList();

        return new PagedResult<SupplierQuotationDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
