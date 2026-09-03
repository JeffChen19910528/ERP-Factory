using ERP.Modules.Audit.Domain.AuditLogs;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Audit.Infrastructure.Persistence.Repositories;

public sealed class AuditLogRepository(AuditDbContext dbContext) : EfRepository<AuditLog, Guid>(dbContext), IAuditLogRepository
{
}
