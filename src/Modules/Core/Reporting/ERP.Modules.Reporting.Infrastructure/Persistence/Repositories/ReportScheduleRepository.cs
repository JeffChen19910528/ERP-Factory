using ERP.Modules.Reporting.Domain.ReportSchedules;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Reporting.Infrastructure.Persistence.Repositories;

public sealed class ReportScheduleRepository(ReportingDbContext dbContext) : EfRepository<ReportSchedule, Guid>(dbContext), IReportScheduleRepository
{
}
