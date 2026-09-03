using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.CycleCounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICycleCountPlanRepository = global::ERP.Modules.Inventory.Domain.CycleCounts.ICycleCountPlanRepository;

namespace ERP.Modules.Inventory.Application.CycleCounts.Commands.RecordPhysicalCount;

public sealed record RecordPhysicalCountCommand(Guid CycleCountPlanId, Guid TaskId, decimal CountedQuantity, string? Remark) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CycleCountPlan";
    public string Action => "RecordPhysicalCount";
    public string? EntityId => CycleCountPlanId.ToString();
}

public sealed class RecordPhysicalCountCommandValidator : AbstractValidator<RecordPhysicalCountCommand>
{
    public RecordPhysicalCountCommandValidator()
    {
        RuleFor(x => x.CycleCountPlanId).NotEmpty();
        RuleFor(x => x.TaskId).NotEmpty();
        RuleFor(x => x.CountedQuantity).GreaterThanOrEqualTo(0);
    }
}

public sealed class RecordPhysicalCountCommandHandler(
    ICycleCountPlanRepository planRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<RecordPhysicalCountCommand>
{
    public async Task Handle(RecordPhysicalCountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var plan = await planRepository.GetByIdAsync(request.CycleCountPlanId, cancellationToken)
            ?? throw new EntityNotFoundException("CycleCountPlan", request.CycleCountPlanId);

        plan.EnsureBelongsToCompany(companyId);
        plan.RecordTaskCount(request.TaskId, request.CountedQuantity, request.Remark);

        planRepository.Update(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
