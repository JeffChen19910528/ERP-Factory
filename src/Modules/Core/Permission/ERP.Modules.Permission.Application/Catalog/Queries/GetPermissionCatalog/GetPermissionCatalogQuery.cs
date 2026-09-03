using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Permission.Domain.Catalog;
using MediatR;

namespace ERP.Modules.Permission.Application.Catalog.Queries.GetPermissionCatalog;

public sealed record PermissionDefinitionDto(Guid Id, string Code, string Module, string Resource, string Action, string? Description, string Status);

public sealed record GetPermissionCatalogQuery : IQuery<IReadOnlyCollection<PermissionDefinitionDto>>;

public interface IPermissionCatalogReadStore
{
    Task<IReadOnlyCollection<PermissionDefinitionDto>> GetAllAsync(CancellationToken cancellationToken = default);
}

public sealed class GetPermissionCatalogQueryHandler(IPermissionCatalogReadStore readStore)
    : IRequestHandler<GetPermissionCatalogQuery, IReadOnlyCollection<PermissionDefinitionDto>>
{
    public Task<IReadOnlyCollection<PermissionDefinitionDto>> Handle(GetPermissionCatalogQuery request, CancellationToken cancellationToken) =>
        readStore.GetAllAsync(cancellationToken);
}
