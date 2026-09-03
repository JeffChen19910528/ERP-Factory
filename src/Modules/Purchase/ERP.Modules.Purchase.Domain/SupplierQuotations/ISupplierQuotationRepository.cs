using ERP.SharedKernel.Domain;

namespace ERP.Modules.Purchase.Domain.SupplierQuotations;

public interface ISupplierQuotationRepository : IRepository<SupplierQuotation, Guid>
{
    Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default);

    Task<SupplierQuotation?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default);

    /// <summary>Loads every Supplier Quotation referencing the given Rfq - backs comparison (BA spec's
    /// "Comparison / Scoring" section), which operates over the full set, not one aggregate at a time.</summary>
    Task<IReadOnlyCollection<SupplierQuotation>> GetByRfqIdAsync(Guid rfqId, CancellationToken cancellationToken = default);
}
