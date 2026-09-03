using ERP.Modules.Reporting.Domain.ReportExecutions;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.Repositories;

public sealed class ReportExecutionRepository(ReportingDbContext dbContext) : EfRepository<ReportExecution, Guid>(dbContext), IReportExecutionRepository
{
}
