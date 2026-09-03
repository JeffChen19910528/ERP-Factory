using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Costing.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;

namespace ERP.Modules.Inventory.Application.Costing.Commands.UpdateStandardCost;

/// <summary>The one legitimate manually-settable cost value (Business Rule 1) - a Standard Cost is by
/// definition a manually-chosen target, not a computed actual cost, which is why this does not violate "Cost
/// shall never be manually modified".</summary>
public sealed record UpdateStandardCostCommand(Guid CostingPolicyId, decimal StandardCost) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CostingPolicy";
    public string Action => "UpdateStandardCost";
    public string? EntityId => CostingPolicyId.ToString();
}

public sealed class UpdateStandardCostCommandValidator : AbstractValidator<UpdateStandardCostCommand>
{
    public UpdateStandardCostCommandValidator()
    {
        RuleFor(x => x.CostingPolicyId).NotEmpty();
        RuleFor(x => x.StandardCost).GreaterThanOrEqualTo(0);
    }
}

public sealed class UpdateStandardCostCommandHandler(
    ICostingPolicyRepository costingPolicyRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<UpdateStandardCostCommand>
{
    public async Task Handle(UpdateStandardCostCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var policy = await costingPolicyRepository.GetByIdAsync(request.CostingPolicyId, cancellationToken)
            ?? throw new EntityNotFoundException("CostingPolicy", request.CostingPolicyId);

        policy.EnsureBelongsToCompany(companyId);

        policy.UpdateStandardCost(request.StandardCost, currentUser.UserId);

        costingPolicyRepository.Update(policy);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
