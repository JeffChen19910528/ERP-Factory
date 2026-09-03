using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Dtos;
using ERP.Modules.Dashboard.Application.DashboardDefinitions.Mapping;
using ERP.Modules.Dashboard.Domain.DashboardDefinitions;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Dashboard.Application.DashboardDefinitions.Queries.GetDashboardDefinitionById;

public sealed record GetDashboardDefinitionByIdQuery(Guid DashboardDefinitionId) : IQuery<DashboardDefinitionDto>;

public sealed class GetDashboardDefinitionByIdQueryHandler(IDashboardDefinitionRepository repository)
    : IRequestHandler<GetDashboardDefinitionByIdQuery, DashboardDefinitionDto>
{
    public async Task<DashboardDefinitionDto> Handle(GetDashboardDefinitionByIdQuery request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.DashboardDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(DashboardDefinition), request.DashboardDefinitionId);

        return definition.ToDto();
    }
}
