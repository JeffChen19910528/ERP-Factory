using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Workflow.Application.Definitions.Dtos;
using ERP.Modules.Workflow.Application.Definitions.Mapping;
using ERP.Modules.Workflow.Domain.Definitions;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Workflow.Application.Definitions.Queries.GetWorkflowDefinitionById;

public sealed record GetWorkflowDefinitionByIdQuery(Guid WorkflowDefinitionId) : IQuery<WorkflowDefinitionDto>;

public sealed class GetWorkflowDefinitionByIdQueryHandler(IWorkflowDefinitionRepository repository)
    : IRequestHandler<GetWorkflowDefinitionByIdQuery, WorkflowDefinitionDto>
{
    public async Task<WorkflowDefinitionDto> Handle(GetWorkflowDefinitionByIdQuery request, CancellationToken cancellationToken)
    {
        var definition = await repository.GetByIdAsync(request.WorkflowDefinitionId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowDefinition", request.WorkflowDefinitionId);

        return definition.ToDto();
    }
}
