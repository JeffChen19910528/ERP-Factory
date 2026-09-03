using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;

namespace ERP.Modules.Sales.Application.Promotions.Commands.ArchivePromotion;

public sealed record ArchivePromotionCommand(Guid PromotionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Promotion";
    public string Action => "Archive";
    public string? EntityId => PromotionId.ToString();
}

public sealed class ArchivePromotionCommandValidator : AbstractValidator<ArchivePromotionCommand>
{
    public ArchivePromotionCommandValidator() => RuleFor(x => x.PromotionId).NotEmpty();
}

/// <summary>Mirrors the domain transition onto the linked RuleDefinition (Archive is a soft delete on both
/// sides) - see DeactivatePromotionCommandHandler's own doc comment.</summary>
public sealed class ArchivePromotionCommandHandler(
    PromotionRepository promotionRepository,
    IPromotionRuleEngineService ruleEngineService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchivePromotionCommand>
{
    public async Task Handle(ArchivePromotionCommand request, CancellationToken cancellationToken)
    {
        var promotion = await promotionRepository.GetByIdAsync(request.PromotionId, cancellationToken)
            ?? throw new EntityNotFoundException("Promotion", request.PromotionId);

        promotion.Archive(currentUser.UserId);

        if (promotion.RuleDefinitionId is { } ruleDefinitionId)
        {
            await ruleEngineService.ArchiveAsync(ruleDefinitionId, cancellationToken);
        }

        promotionRepository.Update(promotion);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
