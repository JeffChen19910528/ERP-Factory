using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Batches.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Batches.Commands.UpdateBatchDetails;

public sealed record UpdateBatchDetailsCommand(
    Guid BatchId, Guid? LotId, DateOnly? ManufacturingDate, DateOnly? ExpirationDate, string? SupplierBatchNumber, string? Remark)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Batch";
    public string Action => "UpdateDetails";
    public string? EntityId => BatchId.ToString();
}

public sealed class UpdateBatchDetailsCommandValidator : AbstractValidator<UpdateBatchDetailsCommand>
{
    public UpdateBatchDetailsCommandValidator() => RuleFor(x => x.BatchId).NotEmpty();
}

public sealed class UpdateBatchDetailsCommandHandler(
    IBatchRepository batchRepository, ILotRepository lotRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<UpdateBatchDetailsCommand>
{
    public async Task Handle(UpdateBatchDetailsCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var batch = await batchRepository.GetByIdAsync(request.BatchId, cancellationToken)
            ?? throw new EntityNotFoundException("Batch", request.BatchId);

        batch.EnsureBelongsToCompany(companyId);

        if (request.LotId.HasValue)
        {
            var lot = await lotRepository.GetByIdAsync(request.LotId.Value, cancellationToken)
                ?? throw new EntityNotFoundException("Lot", request.LotId.Value);

            if (lot.CompanyId != companyId)
            {
                throw new EntityNotFoundException("Lot", request.LotId.Value);
            }

            if (lot.ProductId != batch.ProductId)
            {
                throw new BusinessRuleViolationException("BATCH_LOT_PRODUCT_MISMATCH", "The referenced Lot belongs to a different Product.");
            }
        }

        batch.UpdateDetails(request.LotId, request.ManufacturingDate, request.ExpirationDate, request.SupplierBatchNumber, request.Remark, currentUser.UserId);

        batchRepository.Update(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
