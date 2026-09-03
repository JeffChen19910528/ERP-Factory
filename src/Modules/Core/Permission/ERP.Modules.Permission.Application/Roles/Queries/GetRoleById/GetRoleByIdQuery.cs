using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Permission.Application.Roles.Dtos;
using ERP.Modules.Permission.Application.Roles.Mapping;
using ERP.Modules.Permission.Domain.Roles;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Permission.Application.Roles.Queries.GetRoleById;

public sealed record GetRoleByIdQuery(Guid RoleId) : IQuery<RoleDto>;

public sealed class GetRoleByIdQueryHandler(IRoleRepository roleRepository) : IRequestHandler<GetRoleByIdQuery, RoleDto>
{
    public async Task<RoleDto> Handle(GetRoleByIdQuery request, CancellationToken cancellationToken)
    {
        var role = await roleRepository.GetByIdAsync(request.RoleId, cancellationToken)
            ?? throw new EntityNotFoundException("Role", request.RoleId);

        return role.ToDto();
    }
}
