using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.Shipments;

public interface IShipmentRepository : IRepository<Shipment, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    /// <summary>Every non-Cancelled Shipment for a Sales Order - used to compute how much of each
    /// SalesOrderLine has shipped so far, across possibly several Shipments ("Multiple Shipments").</summary>
    Task<IReadOnlyList<Shipment>> GetBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken = default);
}
