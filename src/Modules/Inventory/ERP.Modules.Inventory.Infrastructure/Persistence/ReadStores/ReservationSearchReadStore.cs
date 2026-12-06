using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.Modules.Inventory.Application.Reservations.Mapping;
using ERP.Modules.Inventory.Application.Reservations.Queries.SearchReservations;
using Microsoft.EntityFrameworkCore;
using InventoryReservationStatus = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservationStatus;

namespace ERP.Modules.Inventory.Infrastructure.Persistence.ReadStores;

public sealed class ReservationSearchReadStore(InventoryDbContext dbContext) : IReservationSearchReadStore
{
    public async Task<PagedResult<InventoryReservationDto>> SearchAsync(
        Guid companyId, PagedQueryParameters parameters, string? status, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Reservations.AsNoTracking().Where(r => r.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(r => r.SourceEntityId.Contains(keyword) || r.SourceModule.Contains(keyword));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<InventoryReservationStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(r => r.Status == parsedStatus);
        }

        query = query.OrderByDescending(r => r.CreatedAt);

        var totalCount = await query.LongCountAsync(cancellationToken);

        var reservations = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = reservations.Select(r => r.ToDto()).ToList();

        return new PagedResult<InventoryReservationDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
