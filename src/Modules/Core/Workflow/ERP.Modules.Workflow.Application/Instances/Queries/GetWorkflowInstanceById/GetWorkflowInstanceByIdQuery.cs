using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Workflow.Application.Instances.Dtos;
using ERP.Modules.Workflow.Application.Instances.Mapping;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Queries.GetWorkflowInstanceById;

public sealed record GetWorkflowInstanceByIdQuery(Guid WorkflowInstanceId) : IQuery<WorkflowInstanceDto>;

public sealed class GetWorkflowInstanceByIdQueryHandler(IWorkflowInstanceRepository repository)
    : IRequestHandler<GetWorkflowInstanceByIdQuery, WorkflowInstanceDto>
{
    public async Task<WorkflowInstanceDto> Handle(GetWorkflowInstanceByIdQuery request, CancellationToken cancellationToken)
    {
        var instance = await repository.GetByIdAsync(request.WorkflowInstanceId, cancellationToken)
            ?? throw new EntityNotFoundException("WorkflowInstance", request.WorkflowInstanceId);

        return instance.ToDto();
    }
}
