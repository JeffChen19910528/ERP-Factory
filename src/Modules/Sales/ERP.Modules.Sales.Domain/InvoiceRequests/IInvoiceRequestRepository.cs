using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.InvoiceRequests;

public interface IInvoiceRequestRepository : IRepository<InvoiceRequest, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    Task<InvoiceRequest?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    /// <summary>Every non-Cancelled InvoiceRequest for a Sales Order - used to compute how much of each
    /// SalesOrderLine has already been requested for invoicing so far, across possibly several
    /// InvoiceRequests raised against different Shipments of the same order.</summary>
    Task<IReadOnlyList<InvoiceRequest>> GetBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken = default);
}
