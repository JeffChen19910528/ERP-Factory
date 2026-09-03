using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.GoodsReceipts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Commands.CancelGoodsReceipt;

public sealed record CancelGoodsReceiptCommand(Guid GoodsReceiptId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "GoodsReceipt";
    public string Action => "Cancel";
    public string? EntityId => GoodsReceiptId.ToString();
}

public sealed class CancelGoodsReceiptCommandValidator : AbstractValidator<CancelGoodsReceiptCommand>
{
    public CancelGoodsReceiptCommandValidator() => RuleFor(x => x.GoodsReceiptId).NotEmpty();
}

/// <summary>Cancelling releases any quantity this Goods Receipt had claimed back to its source Purchase
/// Order line's remaining pool - falls directly out of GetReceivedQuantityAsync's own `Status != Cancelled`
/// filter, no special-case code needed here.</summary>
public sealed class CancelGoodsReceiptCommandHandler(
    IGoodsReceiptRepository goodsReceiptRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CancelGoodsReceiptCommand>
{
    public async Task Handle(CancelGoodsReceiptCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var receipt = await goodsReceiptRepository.GetByIdAsync(request.GoodsReceiptId, cancellationToken)
            ?? throw new EntityNotFoundException("GoodsReceipt", request.GoodsReceiptId);

        receipt.EnsureBelongsToCompany(companyId);
        receipt.Cancel(currentUser.UserId);

        goodsReceiptRepository.Update(receipt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
