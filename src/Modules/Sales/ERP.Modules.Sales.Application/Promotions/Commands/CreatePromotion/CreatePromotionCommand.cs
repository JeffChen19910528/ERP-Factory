using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PromotionAggregate = global::ERP.Modules.Sales.Domain.Promotions.Promotion;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;
using PromotionType = global::ERP.Modules.Sales.Domain.Promotions.PromotionType;

namespace ERP.Modules.Sales.Application.Promotions.Commands.CreatePromotion;

public sealed record CreatePromotionCommand(
    string Code,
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
    string? ProductCategory) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Promotion";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreatePromotionCommandValidator : AbstractValidator<CreatePromotionCommand>
{
    public CreatePromotionCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.PromotionType).IsInEnum();
        RuleFor(x => x.Priority).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DiscountValue).GreaterThan(0).When(x => x.DiscountValue.HasValue);
        RuleFor(x => x.BuyQuantity).GreaterThan(0).When(x => x.BuyQuantity.HasValue);
        RuleFor(x => x.GetQuantity).GreaterThan(0).When(x => x.GetQuantity.HasValue);
    }
}

/// <summary>Enforces Code uniqueness at Create time (no other version of this Code may already exist) -
/// versioning a Promotion goes exclusively through CreateNewPromotionVersionCommand from then on.</summary>
public sealed class CreatePromotionCommandHandler(
    PromotionRepository promotionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreatePromotionCommand, Guid>
{
    public async Task<Guid> Handle(CreatePromotionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Promotion.");

        var existingVersions = await promotionRepository.GetByCodeAsync(currentUser.TenantId, request.Code, cancellationToken);
        if (existingVersions.Count > 0)
        {
            throw new BusinessRuleViolationException("PROMOTION_CODE_ALREADY_EXISTS", $"A promotion with code '{request.Code}' already exists.");
        }

        var promotion = PromotionAggregate.Create(
            currentUser.TenantId, companyId, request.Code, request.Name, request.PromotionType, request.DiscountValue,
            request.BuyQuantity, request.GetQuantity, request.EffectiveFrom, request.EffectiveTo, request.Priority,
            request.CustomerIds, request.CustomerCategory, request.ProductIds, request.ProductCategory, currentUser.UserId);

        promotionRepository.Add(promotion);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return promotion.Id;
    }
}
