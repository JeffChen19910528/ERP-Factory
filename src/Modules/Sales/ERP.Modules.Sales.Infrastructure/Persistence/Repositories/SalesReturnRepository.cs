using Microsoft.EntityFrameworkCore;
using ISalesReturnRepository = global::ERP.Modules.Sales.Domain.SalesReturns.ISalesReturnRepository;
using SalesReturnEntity = global::ERP.Modules.Sales.Domain.SalesReturns.SalesReturn;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Sales.Infrastructure.Persistence.Repositories;

public sealed class SalesReturnRepository(SalesDbContext dbContext) : EfRepository<SalesReturnEntity, Guid>(dbContext), ISalesReturnRepository
{
    public Task<bool> CodeExistsAsync(Guid companyId, string code, CancellationToken cancellationToken = default) =>
        dbContext.SalesReturns.AnyAsync(r => r.CompanyId == companyId && r.Code == code, cancellationToken);

    public async Task<SalesReturnEntity?> GetByWorkflowInstanceIdAsync(Guid workflowInstanceId, CancellationToken cancellationToken = default) =>
        await dbContext.SalesReturns.FirstOrDefaultAsync(r => r.WorkflowInstanceId == workflowInstanceId, cancellationToken);

}
