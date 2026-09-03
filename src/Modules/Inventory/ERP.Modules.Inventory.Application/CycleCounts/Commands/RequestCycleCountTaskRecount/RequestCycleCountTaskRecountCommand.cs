using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.Commands.RequestCycleCountTaskRecount;

public sealed record RequestCycleCountTaskRecountCommand(Guid CycleCountPlanId, Guid TaskId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CycleCountPlan";
    public string Action => "RequestRecount";
    public string? EntityId => CycleCountPlanId.ToString();
}

public sealed class RequestCycleCountTaskRecountCommandValidator : AbstractValidator<RequestCycleCountTaskRecountCommand>
{
    public RequestCycleCountTaskRecountCommandValidator()
    {
        RuleFor(x => x.CycleCountPlanId).NotEmpty();
        RuleFor(x => x.TaskId).NotEmpty();
    }
}

public sealed class RequestCycleCountTaskRecountCommandHandler(
    ICycleCountPlanRepository planRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<RequestCycleCountTaskRecountCommand>
{
    public async Task Handle(RequestCycleCountTaskRecountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var plan = await planRepository.GetByIdAsync(request.CycleCountPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CycleCountPlan", request.CycleCountPlanId);

        plan.EnsureBelongsToCompany(companyId);
        plan.RequestTaskRecount(request.TaskId);

        planRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
