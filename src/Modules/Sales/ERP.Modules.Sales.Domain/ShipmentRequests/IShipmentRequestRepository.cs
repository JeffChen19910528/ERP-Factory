using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.ShipmentRequests;

public interface IShipmentRequestRepository : IRepository<ShipmentRequest, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);
}
