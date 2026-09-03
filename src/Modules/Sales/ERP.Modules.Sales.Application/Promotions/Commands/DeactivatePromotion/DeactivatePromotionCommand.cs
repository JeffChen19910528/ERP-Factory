using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;

namespace ERP.Modules.Sales.Application.Promotions.Commands.DeactivatePromotion;

public sealed record DeactivatePromotionCommand(Guid PromotionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Promotion";
    public string Action => "Deactivate";
    public string? EntityId => PromotionId.ToString();
}

public sealed class DeactivatePromotionCommandValidator : AbstractValidator<DeactivatePromotionCommand>
{
    public DeactivatePromotionCommandValidator() => RuleFor(x => x.PromotionId).NotEmpty();
}

/// <summary>Mirrors the domain transition onto the linked RuleDefinition in Rule Engine, so a Deactivated
/// Promotion can no longer win an evaluation - the two systems' Status must never drift apart.</summary>
public sealed class DeactivatePromotionCommandHandler(
    PromotionRepository promotionRepository,
    IPromotionRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivatePromotionCommand>
{
    public async Task Handle(DeactivatePromotionCommand request, CancellationToken cancellationToken)
    {
        var promotion = await promotionRepository.GetByIdAsync(request.PromotionId, cancellationToken)
            ?? throw new EntityNotFoundException("Promotion", request.PromotionId);

        promotion.Deactivate(currentUser.UserId);

        if (promotion.RuleDefinitionId is { } ruleDefinitionId)
        {
            await ruleEngineService.DeactivateAsync(ruleDefinitionId, cancellationToken);
        }

        promotionRepository.Update(promotion);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
