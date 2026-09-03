using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Workflow.Application.Instances.Dtos;
using ERP.Modules.Workflow.Application.Instances.Mapping;
using ERP.Modules.Workflow.Domain.Instances;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.Modules.Workflow.Application.Instances.Queries.GetPendingApproval;

/// <summary>Backs the "My Pending Tasks" / "Approval Queue" dashboard widget (ApprovalWorkflow.md).</summary>
public sealed record GetPendingApprovalQuery : IQuery<IReadOnlyCollection<WorkflowInstanceDto>>;

public sealed class GetPendingApprovalQueryHandler(IWorkflowInstanceRepository repository, ICurrentUserContext currentUser)
    : IRequestHandler<GetPendingApprovalQuery, IReadOnlyCollection<WorkflowInstanceDto>>
{
    public async Task<IReadOnlyCollection<WorkflowInstanceDto>> Handle(GetPendingApprovalQuery request, CancellationToken cancellationToken)
    {
        var instances = await repository.GetPendingApprovalAsync(currentUser.TenantId, cancellationToken);
        return instances.Select(i => i.ToDto()).ToArray();
    }
}
