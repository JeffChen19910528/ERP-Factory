using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.Commands.CancelCycleCountPlan;

public sealed record CancelCycleCountPlanCommand(Guid CycleCountPlanId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CycleCountPlan";
    public string Action => "Cancel";
    public string? EntityId => CycleCountPlanId.ToString();
}

public sealed class CancelCycleCountPlanCommandValidator : AbstractValidator<CancelCycleCountPlanCommand>
{
    public CancelCycleCountPlanCommandValidator() => RuleFor(x => x.CycleCountPlanId).NotEmpty();
}

public sealed class CancelCycleCountPlanCommandHandler(
    ICycleCountPlanRepository planRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelCycleCountPlanCommand>
{
    public async Task Handle(CancelCycleCountPlanCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var plan = await planRepository.GetByIdAsync(request.CycleCountPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CycleCountPlan", request.CycleCountPlanId);

        plan.EnsureBelongsToCompany(companyId);
        plan.Cancel(currentUser.UserId);

        planRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
