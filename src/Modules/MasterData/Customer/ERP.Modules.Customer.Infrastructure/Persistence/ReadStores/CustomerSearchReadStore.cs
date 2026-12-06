using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Customer.Application.Customers.Dtos;
using ERP.Modules.Customer.Application.Customers.Queries.SearchCustomers;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Customer.Infrastructure.Persistence.ReadStores;

public sealed class CustomerSearchReadStore(CustomerDbContext dbContext) : ICustomerSearchReadStore
{
    public async Task<PagedResult<CustomerDto>> SearchAsync(
        Guid companyId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Customers.AsNoTracking().Where(c => c.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(c => c.Code.Contains(keyword) || c.Name.Contains(keyword));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(c => c.Code) : query.OrderBy(c => c.Code),
            "createdAt" => parameters.Descending ? query.OrderByDescending(c => c.CreatedAt) : query.OrderBy(c => c.CreatedAt),
            _ => query.OrderBy(c => c.Name)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var customers = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = customers.Select(c => new CustomerDto(
            c.Id, c.Code, c.Name, c.ShortName, c.Type.ToString(), c.Category.ToString(), c.Status.ToString(),
            c.CreditLimit, c.CreditRating.ToString(), c.BlockedReason,
            c.PreferredCurrencyId, c.PreferredWarehouseId, c.PreferredTaxProfileId,
            c.Addresses.Select(a => new CustomerAddressDto(a.Id, a.Type.ToString(), a.Line1, a.Line2, a.City, a.State, a.PostalCode, a.CountryCode, a.IsPrimary)).ToArray(),
            c.Contacts.Select(x => new CustomerContactDto(x.Id, x.Name, x.Title, x.Email != null ? x.Email.Value : null, x.Phone, x.IsPrimary)).ToArray()
        )).ToList();

        return new PagedResult<CustomerDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
