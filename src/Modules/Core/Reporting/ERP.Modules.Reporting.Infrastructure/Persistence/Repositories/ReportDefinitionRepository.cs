using ERP.Modules.Reporting.Domain.ReportDefinitions;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.Repositories;

public sealed class ReportDefinitionRepository(ReportingDbContext dbContext) : EfRepository<ReportDefinition, Guid>(dbContext), IReportDefinitionRepository
{
    public Task<bool> CodeExistsAsync(Guid tenantId, string code, CancellationToken cancellationToken = default) =>
        dbContext.ReportDefinitions.AnyAsync(r => r.TenantId == tenantId && r.Code == code, cancellationToken);

}
