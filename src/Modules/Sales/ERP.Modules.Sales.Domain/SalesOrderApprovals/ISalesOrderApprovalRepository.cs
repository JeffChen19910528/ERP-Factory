using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.SalesOrderApprovals;

public interface ISalesOrderApprovalRepository : IRepository<SalesOrderApproval, Guid>
{
    Task<SalesOrderApproval?> GetBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken = default);

    Task<SalesOrderApproval?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
