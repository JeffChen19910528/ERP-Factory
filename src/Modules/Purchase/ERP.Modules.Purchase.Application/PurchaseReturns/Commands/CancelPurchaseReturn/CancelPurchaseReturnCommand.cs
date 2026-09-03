using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.PurchaseReturns.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPurchaseReturnRepository = global::ERP.Modules.Purchase.Domain.PurchaseReturns.IPurchaseReturnRepository;

namespace ERP.Modules.Purchase.Application.PurchaseReturns.Commands.CancelPurchaseReturn;

public sealed record CancelPurchaseReturnCommand(Guid PurchaseReturnId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseReturn";
    public string Action => "Cancel";
    public string? EntityId => PurchaseReturnId.ToString();
}

public sealed class CancelPurchaseReturnCommandValidator : AbstractValidator<CancelPurchaseReturnCommand>
{
    public CancelPurchaseReturnCommandValidator() => RuleFor(x => x.PurchaseReturnId).NotEmpty();
}

/// <summary>Cancelling releases any quantity this Purchase Return had claimed back to its source Goods
/// Receipt line's remaining pool - falls directly out of GetReturnedQuantityAsync's own `Status !=
/// Cancelled` filter, no special-case code needed here.</summary>
public sealed class CancelPurchaseReturnCommandHandler(
    IPurchaseReturnRepository purchaseReturnRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelPurchaseReturnCommand>
{
    public async Task Handle(CancelPurchaseReturnCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var purchaseReturn = await purchaseReturnRepository.GetByIdAsync(request.PurchaseReturnId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseReturn", request.PurchaseReturnId);

        purchaseReturn.EnsureBelongsToCompany(companyId);
        purchaseReturn.Cancel(currentUser.UserId);

        purchaseReturnRepository.Update(purchaseReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
