using Microsoft.EntityFrameworkCore;
using IQuotationRepository = global::ERP.Modules.Sales.Domain.Quotations.IQuotationRepository;
using QuotationEntity = global::ERP.Modules.Sales.Domain.Quotations.Quotation;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class QuotationRepository(SalesDbContext dbContext) : EfRepository<QuotationEntity, Guid>(dbContext), IQuotationRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.Quotations.AnyAsync(q => q.CompanyId == companyId && q.Code == code, cancellationToken);

    public async Task<QuotationEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.Quotations.FirstOrDefaultAsync(q => q.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
