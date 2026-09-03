using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;

namespace ERP.Modules.Sales.Application.CommissionPlans.Commands.ArchiveCommissionPlan;

public sealed record ArchiveCommissionPlanCommand(Guid CommissionPlanId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionPlan";
    public string Action => "Archive";
    public string? EntityId => CommissionPlanId.ToString();
}

public sealed class ArchiveCommissionPlanCommandValidator : AbstractValidator<ArchiveCommissionPlanCommand>
{
    public ArchiveCommissionPlanCommandValidator() => RuleFor(x => x.CommissionPlanId).NotEmpty();
}

public sealed class ArchiveCommissionPlanCommandHandler(
    CommissionPlanRepository commissionPlanRepository,
    ICommissionRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveCommissionPlanCommand>
{
    public async Task Handle(ArchiveCommissionPlanCommand request, CancellationToken cancellationToken)
    {
        var plan = await commissionPlanRepository.GetByIdAsync(request.CommissionPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CommissionPlan", request.CommissionPlanId);

        plan.Archive(currentUser.UserId);

        if (plan.RuleDefinitionId is { } ruleDefinitionId)
        {
            await ruleEngineService.ArchiveAsync(ruleDefinitionId, cancellationToken);
        }

        commissionPlanRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
