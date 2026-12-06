using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Supplier.Application.Suppliers.Dtos;
using ERP.Modules.Supplier.Application.Suppliers.Queries.SearchSuppliers;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Supplier.Infrastructure.Persistence.ReadStores;

public sealed class SupplierSearchReadStore(SupplierDbContext dbContext) : ISupplierSearchReadStore
{
    public async Task<PagedResult<SupplierDto>> SearchAsync(
        Guid companyId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Suppliers.AsNoTracking().Where(s => s.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(s => s.Code.Contains(keyword) || s.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(s => s.Code) : query.OrderBy(s => s.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(s => s.CreatedAt) : query.OrderBy(s => s.CreatedAt),
            _ => query.OrderBy(s => s.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var suppliers = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = suppliers.Select(s => new SupplierDto(
            s.Id, s.Code, s.Name, s.ShortName, s.Type.ToString(), s.Category.ToString(), s.Status.ToString(),
            s.PaymentTermDays, s.Rating.ToString(), s.BlockedReason,
            s.PreferredCurrencyId, s.PreferredTaxProfileId,
            s.Addresses.Select(a => new SupplierAddressDto(a.Id, a.Type.ToString(), a.Line1, a.Line2, a.City, a.State, a.PostalCode, a.CountryCode, a.IsPrimary)).ToArray(),
            s.Contacts.Select(x => new SupplierContactDto(x.Id, x.Name, x.Title, x.Email != null ? x.Email.Value : null, x.Phone, x.IsPrimary)).ToArray()
        )).ToList();

        return new PagedResult<SupplierDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
