using Microsoft.EntityFrameworkCore;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;
using SupplierQuotationEntity = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotation;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Purchase.Infrastructure.Persistence.Repositories;

/// <summary>No client-assigned-key owned-collection workaround needed - unlike Rfq's own Suppliers
/// collection, SupplierQuotationLines are only ever added at Create, before the aggregate's first save,
/// matching PurchaseRequestRepository's own simpler baseline case.</summary>
public sealed class SupplierQuotationRepository(PurchaseDbContext dbContext) : EfRepository<SupplierQuotationEntity, Guid>(dbContext), ISupplierQuotationRepository
{
    public async override Task<SupplierQuotationEntity?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierQuotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.Id == id, cancellationToken);

    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.SupplierQuotations.AnyAsync(q => q.CompanyId == companyId && q.Code == code, cancellationToken);

    public async Task<SupplierQuotationEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierQuotations.Include(q => q.Lines).FirstOrDefaultAsync(q => q.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<IReadOnlyCollection<SupplierQuotationEntity>> GetByRfqIdAsync(Guid rfqId, CancellationToken cancellationToken = default) =>
        await dbContext.SupplierQuotations.Include(q => q.Lines).Where(q => q.RfqId == rfqId).ToListAsync(cancellationToken);

}
