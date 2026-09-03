using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Audit.Application.AuditLogs.Dtos;
using MediatR;

namespace ERP.Modules.Audit.Application.AuditLogs.Queries.SearchAuditLogs;

public sealed record SearchAuditLogsQuery(
    Guid TenantId,
    string? ModuleName,
    string? EntityName,
    string? EntityId,
    PagedQueryParameters Parameters) : IQuery<PagedResult<AuditLogDto>>;

public interface IAuditLogSearchReadStore
{
    Task<PagedResult<AuditLogDto>> SearchAsync(
        Guid tenantId,
        string? moduleName,
        string? entityName,
        string? entityId,
        PagedQueryParameters parameters,
        CancellationToken cancellationToken = default);
}

public sealed class SearchAuditLogsQueryHandler(IAuditLogSearchReadStore readStore)
    : IRequestHandler<SearchAuditLogsQuery, PagedResult<AuditLogDto>>
{
    public Task<PagedResult<AuditLogDto>> Handle(SearchAuditLogsQuery request, CancellationToken cancellationToken) =>
        readStore.SearchAsync(request.TenantId, request.ModuleName, request.EntityName, request.EntityId, request.Parameters, cancellationToken);
}
