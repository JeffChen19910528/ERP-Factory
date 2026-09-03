using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Costing.Services;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;

namespace ERP.Modules.Inventory.Application.Costing.Commands.ChangeCostingMethod;

/// <summary>Switching method never retroactively recomputes anything by itself - callers must invoke
/// RecalculateCostCommand afterward (explicit, not implicit), per CostingPolicy.ChangeMethod's own doc
/// comment.</summary>
public sealed record ChangeCostingMethodCommand(Guid CostingPolicyId, CostingMethod Method, decimal? StandardCost) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CostingPolicy";
    public string Action => "ChangeMethod";
    public string? EntityId => CostingPolicyId.ToString();
}

public sealed class ChangeCostingMethodCommandValidator : AbstractValidator<ChangeCostingMethodCommand>
{
    public ChangeCostingMethodCommandValidator()
    {
        RuleFor(x => x.CostingPolicyId).NotEmpty();
        RuleFor(x => x.StandardCost).GreaterThanOrEqualTo(0).When(x => x.StandardCost.HasValue);
    }
}

public sealed class ChangeCostingMethodCommandHandler(
    ICostingPolicyRepository costingPolicyRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ChangeCostingMethodCommand>
{
    public async Task Handle(ChangeCostingMethodCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var policy = await costingPolicyRepository.GetByIdAsync(request.CostingPolicyId, cancellationToken)
            ?? throw new EntityNotFoundException("CostingPolicy", request.CostingPolicyId);

        policy.EnsureBelongsToCompany(companyId);

        policy.ChangeMethod(request.Method, request.StandardCost, currentUser.UserId);

        costingPolicyRepository.Update(policy);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
