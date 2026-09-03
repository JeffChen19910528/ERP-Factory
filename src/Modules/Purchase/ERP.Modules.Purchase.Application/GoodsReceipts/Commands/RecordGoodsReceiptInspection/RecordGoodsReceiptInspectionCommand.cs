using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.GoodsReceipts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using GoodsReceiptInspectionStatus = global::ERP.Modules.Purchase.Domain.GoodsReceipts.GoodsReceiptInspectionStatus;
using IGoodsReceiptRepository = global::ERP.Modules.Purchase.Domain.GoodsReceipts.IGoodsReceiptRepository;

namespace ERP.Modules.Purchase.Application.GoodsReceipts.Commands.RecordGoodsReceiptInspection;

/// <summary>Gated by Purchase.GoodsReceipt.Create - recording an inspection outcome is part of finishing
/// the Draft document, not a distinct action with its own permission (no separate permission was specified
/// for this feature).</summary>
public sealed record RecordGoodsReceiptInspectionCommand(Guid GoodsReceiptId, GoodsReceiptInspectionStatus InspectionStatus) : ICommand, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "GoodsReceipt";
    public string Action => "RecordInspection";
    public string? EntityId => GoodsReceiptId.ToString();
}

public sealed class RecordGoodsReceiptInspectionCommandValidator : AbstractValidator<RecordGoodsReceiptInspectionCommand>
{
    public RecordGoodsReceiptInspectionCommandValidator()
    {
        RuleFor(x => x.GoodsReceiptId).NotEmpty();
        RuleFor(x => x.InspectionStatus).IsInEnum();
    }
}

public sealed class RecordGoodsReceiptInspectionCommandHandler(
    IGoodsReceiptRepository goodsReceiptRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<RecordGoodsReceiptInspectionCommand>
{
    public async Task Handle(RecordGoodsReceiptInspectionCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var receipt = await goodsReceiptRepository.GetByIdAsync(request.GoodsReceiptId, cancellationToken)
            ?? throw new EntityNotFoundException("GoodsReceipt", request.GoodsReceiptId);

        receipt.EnsureBelongsToCompany(companyId);
        receipt.RecordInspection(request.InspectionStatus, currentUser.UserId);

        goodsReceiptRepository.Update(receipt);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
