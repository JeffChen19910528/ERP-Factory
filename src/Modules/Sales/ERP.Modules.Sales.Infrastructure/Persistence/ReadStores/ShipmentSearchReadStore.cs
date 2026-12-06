using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Sales.Application.Shipments.Dtos;
using ERP.Modules.Sales.Application.Shipments.Queries.SearchShipments;
using Microsoft.EntityFrameworkCore;
using ShipmentStatus = global::ERP.Modules.Sales.Domain.Shipments.ShipmentStatus;

namespace ERP.Modules.Sales.Infrastructure.Persistence.ReadStores;

public sealed class ShipmentSearchReadStore(SalesDbContext dbContext) : IShipmentSearchReadStore
{
    public async Task<PagedResult<ShipmentDto>> SearchAsync(Guid companyId, PagedQueryParameters parameters, string? status, CancellationToken cancellationToken = default)
    {
        var query = dbContext.Shipments.AsNoTracking().Where(s => s.CompanyId == companyId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<ShipmentStatus>(status, ignoreCase: true, out var parsedStatus))
        {
            query = query.Where(s => s.Status == parsedStatus);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Keyword))
        {
            var keyword = parameters.Keyword.Trim();
            query = query.Where(s => s.Code.Contains(keyword) || (s.TrackingNumber != null && s.TrackingNumber.Contains(keyword)));
        }

        query = parameters.Sort switch
        {
            "code" => parameters.Descending ? query.OrderByDescending(s => s.Code) : query.OrderBy(s => s.Code),
            _ => query.OrderByDescending(s => s.CreatedAt)
        };

        var totalCount = await query.LongCountAsync(cancellationToken);

        var shipments = await query
            .Skip((parameters.Page - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var items = shipments.Select(s => new ShipmentDto(
            s.Id, s.Code, s.SalesOrderId, s.WarehouseId, s.Status.ToString(), s.CarrierName, s.CarrierService,
            s.TrackingNumber, s.ShippingCost, s.ShipDate, s.EstimatedDeliveryDate, s.ActualDeliveryDate,
            s.DeliveryNote, s.Remark,
            s.Lines.Select(l => new ShipmentLineDto(l.Id, l.SalesOrderLineId, l.ProductId, l.Quantity)).ToArray(),
            s.History.OrderBy(h => h.OccurredAt).Select(h => new ShipmentHistoryEntryDto(
                h.Id, h.Action.ToString(), h.OperatorId, h.WarehouseId, h.CarrierName, h.TrackingNumber, h.Status.ToString(), h.Reason, h.OccurredAt)).ToArray()
        )).ToList();

        return new PagedResult<ShipmentDto>(items, parameters.Page, parameters.PageSize, totalCount);
    }
}
