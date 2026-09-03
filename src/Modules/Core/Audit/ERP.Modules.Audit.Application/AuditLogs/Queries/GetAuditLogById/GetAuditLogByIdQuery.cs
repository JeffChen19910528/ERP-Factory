using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Audit.Application.AuditLogs.Dtos;
using ERP.Modules.Audit.Application.AuditLogs.Mapping;
using ERP.Modules.Audit.Domain.AuditLogs;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Audit.Application.AuditLogs.Queries.GetAuditLogById;

public sealed record GetAuditLogByIdQuery(Guid AuditLogId) : IQuery<AuditLogDto>;

public sealed class GetAuditLogByIdQueryHandler(IAuditLogRepository repository)
    : IRequestHandler<GetAuditLogByIdQuery, AuditLogDto>
{
    public async Task<AuditLogDto> Handle(GetAuditLogByIdQuery request, CancellationToken cancellationToken)
    {
        var auditLog = await repository.GetByIdAsync(request.AuditLogId, cancellationToken)
            ?? throw new EntityNotFoundException("AuditLog", request.AuditLogId);

        return auditLog.ToDto();
    }
}
