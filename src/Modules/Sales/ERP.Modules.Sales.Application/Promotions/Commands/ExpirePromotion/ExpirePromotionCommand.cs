using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;

namespace ERP.Modules.Sales.Application.Promotions.Commands.ExpirePromotion;

public sealed record ExpirePromotionCommand(Guid PromotionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Promotion";
    public string Action => "Expire";
    public string? EntityId => PromotionId.ToString();
}

public sealed class ExpirePromotionCommandValidator : AbstractValidator<ExpirePromotionCommand>
{
    public ExpirePromotionCommandValidator() => RuleFor(x => x.PromotionId).NotEmpty();
}

/// <summary>Mirrors the domain transition onto the linked RuleDefinition (Deactivate, since Rule Engine
/// itself has no separate "Expired" concept beyond its own EffectiveTo date lapsing) so an explicitly
/// Expired campaign can no longer win an evaluation even if an administrator never got around to also
/// Deactivating it first.</summary>
public sealed class ExpirePromotionCommandHandler(
    PromotionRepository promotionRepository,
    IPromotionRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ExpirePromotionCommand>
{
    public async Task Handle(ExpirePromotionCommand request, CancellationToken cancellationToken)
    {
        var promotion = await promotionRepository.GetByIdAsync(request.PromotionId, cancellationToken)
            ?? throw new EntityNotFoundException("Promotion", request.PromotionId);

        promotion.Expire(currentUser.UserId);

        if (promotion.RuleDefinitionId is { } ruleDefinitionId)
        {
            await ruleEngineService.DeactivateAsync(ruleDefinitionId, cancellationToken);
        }

        promotionRepository.Update(promotion);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
