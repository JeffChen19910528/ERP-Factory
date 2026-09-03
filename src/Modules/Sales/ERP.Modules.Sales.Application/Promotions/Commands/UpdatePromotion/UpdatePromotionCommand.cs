using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;
using PromotionType = global::ERP.Modules.Sales.Domain.Promotions.PromotionType;

namespace ERP.Modules.Sales.Application.Promotions.Commands.UpdatePromotion;

public sealed record UpdatePromotionCommand(
    Guid PromotionId,
    string Name,
    PromotionType PromotionType,
    decimal? DiscountValue,
    int? BuyQuantity,
    int? GetQuantity,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo,
    int Priority,
    IReadOnlyCollection<Guid>? CustomerIds,
    string? CustomerCategory,
    IReadOnlyCollection<Guid>? ProductIds,
    string? ProductCategory) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Promotion";
    public string Action => "Update";
    public string? EntityId => PromotionId.ToString();
}

public sealed class UpdatePromotionCommandValidator : AbstractValidator<UpdatePromotionCommand>
{
    public UpdatePromotionCommandValidator()
    {
        RuleFor(x => x.PromotionId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PromotionType).IsInEnum();
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DiscountValue).GreaterThan(0).When(x => x.DiscountValue.HasValue);
        RuleFor(x => x.BuyQuantity).GreaterThan(0).When(x => x.BuyQuantity.HasValue);
        RuleFor(x => x.GetQuantity).GreaterThan(0).When(x => x.GetQuantity.HasValue);
    }
}

/// <summary>Draft-only, per Promotion.Update()'s own guard - once Activated, editing requires
/// CreateNewPromotionVersionCommand first (mirrors UpdateCustomerPriceCommandHandler's own doc comment).</summary>
public sealed class UpdatePromotionCommandHandler(
    PromotionRepository promotionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdatePromotionCommand>
{
    public async Task Handle(UpdatePromotionCommand request, CancellationToken cancellationToken)
    {
        var promotion = await promotionRepository.GetByIdAsync(request.PromotionId, cancellationToken)
            ?? throw new EntityNotFoundException("Promotion", request.PromotionId);

        promotion.Update(
            request.Name, request.PromotionType, request.DiscountValue, request.BuyQuantity, request.GetQuantity,
            request.EffectiveFrom, request.EffectiveTo, request.Priority, request.CustomerIds, request.CustomerCategory,
            request.ProductIds, request.ProductCategory, currentUser.UserId);

        promotionRepository.Update(promotion);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
