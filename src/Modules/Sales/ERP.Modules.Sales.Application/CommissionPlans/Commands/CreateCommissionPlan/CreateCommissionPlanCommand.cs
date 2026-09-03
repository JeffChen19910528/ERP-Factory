using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.CommissionPlans.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CommissionPlanAggregate = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionPlan;
using CommissionPlanRepository = global::ERP.Modules.Sales.Domain.CommissionPlans.ICommissionPlanRepository;
using CommissionRateTier = global::ERP.Modules.Sales.Domain.CommissionPlans.CommissionRateTier;

namespace ERP.Modules.Sales.Application.CommissionPlans.Commands.CreateCommissionPlan;

public sealed record CreateCommissionPlanCommand(
    string Code,
    string Name,
    Guid? SalespersonId,
    string? SalespersonCategory,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<CommissionRateTierDto> Tiers) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "CommissionPlan";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCommissionPlanCommandValidator : AbstractValidator<CreateCommissionPlanCommand>
{
    public CreateCommissionPlanCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Tiers).NotEmpty();
        RuleForEach(x => x.Tiers).ChildRules(tier =>
        {
            tier.RuleFor(t => t.FromAmount).GreaterThanOrEqualTo(0);
            tier.RuleFor(t => t.RatePercentage).GreaterThan(0).LessThanOrEqualTo(100);
        });
    }
}

/// <summary>Enforces Code uniqueness at Create time - versioning a CommissionPlan goes exclusively
/// through CreateNewCommissionPlanVersionCommand from then on, mirrors CreatePromotionCommandHandler.</summary>
public sealed class CreateCommissionPlanCommandHandler(
    CommissionPlanRepository commissionPlanRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCommissionPlanCommand, Guid>
{
    public async Task<Guid> Handle(CreateCommissionPlanCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Commission Plan.");

        var existingVersions = await commissionPlanRepository.GetByCodeAsync(currentUser.TenantId, request.Code, cancellationToken);
        if (existingVersions.Count > 0)
        {
            throw new BusinessRuleViolationException("COMMISSION_PLAN_CODE_ALREADY_EXISTS", $"A commission plan with code '{request.Code}' already exists.");
        }

        var plan = CommissionPlanAggregate.Create(
            currentUser.TenantId, companyId, request.Code, request.Name, request.SalespersonId, request.SalespersonCategory,
            request.EffectiveFrom, request.EffectiveTo, request.Priority, ToTiers(request.Tiers), currentUser.UserId);

        commissionPlanRepository.Add(plan);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return plan.Id;
    }

    internal static IReadOnlyCollection<CommissionRateTier> ToTiers(IReadOnlyCollection<CommissionRateTierDto> tiers) =>
        tiers.Select(t => new CommissionRateTier(t.FromAmount, t.ToAmount, t.RatePercentage)).ToArray();
}
