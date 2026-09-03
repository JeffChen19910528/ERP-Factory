using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.Application.CommissionPlans.Commands.DeactivateCommissionPlan;

public sealed record DeactivateCommissionPlanCommand(Guid CommissionPlanId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionPlan";
    public string Action => "Deactivate";
    public string? EntityId => CommissionPlanId.ToString();
}

public sealed class DeactivateCommissionPlanCommandValidator : AbstractValidator<DeactivateCommissionPlanCommand>
{
    public DeactivateCommissionPlanCommandValidator() => RuleFor(x => x.CommissionPlanId).NotEmpty();
}

public sealed class DeactivateCommissionPlanCommandHandler(
    CommissionPlanRepository commissionPlanRepository,
    ICommissionRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateCommissionPlanCommand>
{
    public async Task Handle(DeactivateCommissionPlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await commissionPlanRepository.GetByIdAsync(request.CommissionPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionPlan", request.CommissionPlanId);

        plan.Deactivate(currentUser.UserId);

        if (plan.RuleDefinitionId is { } ruleDefinitionId)
        {
            await ruleEngineService.DeactivateAsync(ruleDefinitionId, cancellationToken);
        }

        commissionPlanRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
