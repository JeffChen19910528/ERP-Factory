using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PromotionRepository = global::ERP.Modules.Sales.Domain.Promotions.IPromotionRepository;

namespace ERP.Modules.Sales.Application.Promotions.Commands.CreateNewPromotionVersion;

/// <summary>The Sales-side entry point for "I want to edit this Active/Inactive Promotion": produces a
/// new Draft Promotion (same Code, Version + 1) an administrator can then Update() and Activate() -
/// mirrors Rule Engine's own CreateNewRuleVersionCommand exactly (Promotion.CreateNewVersion delegates to
/// the identical pattern). See Promotion.cs's own doc comment for why this exists as a thin wrapper around
/// the aggregate rather than a second versioning concept.</summary>
public sealed record CreateNewPromotionVersionCommand(Guid PromotionId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Promotion";
    public string Action => "CreateNewVersion";
    public string? EntityId => PromotionId.ToString();
}

public sealed class CreateNewPromotionVersionCommandValidator : AbstractValidator<CreateNewPromotionVersionCommand>
{
    public CreateNewPromotionVersionCommandValidator() => RuleFor(x => x.PromotionId).NotEmpty();
}

public sealed class CreateNewPromotionVersionCommandHandler(
    PromotionRepository promotionRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateNewPromotionVersionCommand, Guid>
{
    public async Task<Guid> Handle(CreateNewPromotionVersionCommand request, CancellationToken cancellationToken)
    {
        var promotion = await promotionRepository.GetByIdAsync(request.PromotionId, cancellationToken)
            ?? throw new EntityNotFoundException("Promotion", request.PromotionId);

        var newVersion = promotion.CreateNewVersion(currentUser.UserId);

        promotionRepository.Update(promotion);
        promotionRepository.Add(newVersion);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return newVersion.Id;
    }
}
