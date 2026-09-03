using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.SalesReturns;

public interface ISalesReturnRepository : IRepository<SalesReturn, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    Task<SalesReturn?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
