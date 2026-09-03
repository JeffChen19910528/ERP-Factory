using Microsoft.EntityFrameworkCore;
using IShipmentRequestRepository = global::ERP.Modules.Sales.Domain.ShipmentRequests.IShipmentRequestRepository;
using ShipmentRequestEntity = global::ERP.Modules.Sales.Domain.ShipmentRequests.ShipmentRequest;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class ShipmentRequestRepository(SalesDbContext dbContext) : EfRepository<ShipmentRequestEntity, Guid>(dbContext), IShipmentRequestRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.ShipmentRequests.AnyAsync(s => s.CompanyId == companyId && s.Code == code, cancellationToken);

}
