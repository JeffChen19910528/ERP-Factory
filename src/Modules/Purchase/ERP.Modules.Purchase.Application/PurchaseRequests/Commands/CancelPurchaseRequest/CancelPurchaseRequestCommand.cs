using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.PurchaseRequests.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.Commands.CancelPurchaseRequest;

public sealed record CancelPurchaseRequestCommand(Guid PurchaseRequestId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseRequest";
    public string Action => "Cancel";
    public string? EntityId => PurchaseRequestId.ToString();
}

public sealed class CancelPurchaseRequestCommandValidator : AbstractValidator<CancelPurchaseRequestCommand>
{
    public CancelPurchaseRequestCommandValidator() => RuleFor(x => x.PurchaseRequestId).NotEmpty();
}

public sealed class CancelPurchaseRequestCommandHandler(
    PurchaseRequestRepository purchaseRequestRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelPurchaseRequestCommand>
{
    public async Task Handle(CancelPurchaseRequestCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var purchaseRequest = await purchaseRequestRepository.GetByIdAsync(request.PurchaseRequestId, cancellationToken)
            ?? throw new EntityNotFoundException("PurchaseRequest", request.PurchaseRequestId);

        purchaseRequest.EnsureBelongsToCompany(companyId);
        purchaseRequest.Cancel(currentUser.UserId);
        purchaseRequestRepository.Update(purchaseRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
