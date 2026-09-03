using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Serials.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;

namespace ERP.Modules.Inventory.Application.Serials.Commands.UpdateSerialDetails;

public sealed record UpdateSerialDetailsCommand(Guid SerialId, Guid? LotId, Guid? BatchId, string? Remark) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Serial";
    public string Action => "UpdateDetails";
    public string? EntityId => SerialId.ToString();
}

public sealed class UpdateSerialDetailsCommandValidator : AbstractValidator<UpdateSerialDetailsCommand>
{
    public UpdateSerialDetailsCommandValidator() => RuleFor(x => x.SerialId).NotEmpty();
}

public sealed class UpdateSerialDetailsCommandHandler(
    ISerialRepository serialRepository, ILotRepository lotRepository, IBatchRepository batchRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateSerialDetailsCommand>
{
    public async Task Handle(UpdateSerialDetailsCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var serial = await serialRepository.GetByIdAsync(request.SerialId, cancellationToken)
            ?? throw new EntityNotFoundException("Serial", request.SerialId);

        serial.EnsureBelongsToCompany(companyId);

        if (request.LotId.HasValue)
        {
            var lot = await lotRepository.GetByIdAsync(request.LotId.Value, cancellationToken)
                ?? throw new EntityNotFoundException("Lot", request.LotId.Value);

            if (lot.CompanyId != companyId)
            {
                throw new EntityNotFoundException("Lot", request.LotId.Value);
            }

            if (lot.ProductId != serial.ProductId)
            {
                throw new BusinessRuleViolationException("SERIAL_LOT_PRODUCT_MISMATCH", "The referenced Lot belongs to a different Product.");
            }
        }

        if (request.BatchId.HasValue)
        {
            var batch = await batchRepository.GetByIdAsync(request.BatchId.Value, cancellationToken)
                ?? throw new EntityNotFoundException("Batch", request.BatchId.Value);

            if (batch.CompanyId != companyId)
            {
                throw new EntityNotFoundException("Batch", request.BatchId.Value);
            }

            if (batch.ProductId != serial.ProductId)
            {
                throw new BusinessRuleViolationException("SERIAL_BATCH_PRODUCT_MISMATCH", "The referenced Batch belongs to a different Product.");
            }
        }

        serial.UpdateDetails(request.LotId, request.BatchId, request.Remark, currentUser.UserId);

        serialRepository.Update(serial);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
