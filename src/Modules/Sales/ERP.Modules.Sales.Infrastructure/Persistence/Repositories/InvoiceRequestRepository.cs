using Microsoft.EntityFrameworkCore;
using IInvoiceRequestRepository = global::ERP.Modules.Sales.Domain.InvoiceRequests.IInvoiceRequestRepository;
using InvoiceRequestEntity = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequest;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class InvoiceRequestRepository(SalesDbContext dbContext) : EfRepository<InvoiceRequestEntity, Guid>(dbContext), IInvoiceRequestRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.InvoiceRequests.AnyAsync(r => r.CompanyId == companyId && r.Code == code, cancellationToken);

    public async Task<InvoiceRequestEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.InvoiceRequests.FirstOrDefaultAsync(r => r.WorkflowInstanceId == workflowInstanceId, cancellationToken);

    public async Task<IReadOnlyList<InvoiceRequestEntity>> GetBySalesOrderIdAsync(Guid salesOrderId, CancellationToken cancellationToken = default) =>
        await dbContext.InvoiceRequests.Where(r => r.SalesOrderId == salesOrderId).ToListAsync(cancellationToken);

}
