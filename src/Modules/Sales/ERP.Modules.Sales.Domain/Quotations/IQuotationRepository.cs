using ERP.SharedKernel.Domain;

namespace ERP.Modules.Sales.Domain.Quotations;

public interface IQuotationRepository : IRepository<Quotation, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    Task<Quotation?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);
}
