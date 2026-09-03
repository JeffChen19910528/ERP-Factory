using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SerialAggregate = global::ERP.Modules.Inventory.Domain.Serials.Serial;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;
using ISerialRepository = global::ERP.Modules.Inventory.Domain.Serials.ISerialRepository;

namespace ERP.Modules.Inventory.Application.Serials.Commands.CreateSerial;

public sealed record CreateSerialCommand(Guid ProductId, string SerialNumber, Guid? LotId, Guid? BatchId, string? Remark)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Serial";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateSerialCommandValidator : AbstractValidator<CreateSerialCommand>
{
    public CreateSerialCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.SerialNumber).NotEmpty();
    }
}

/// <summary>Serial Creation never touches StockItem/InventoryTransaction - see
/// docs/specifications/usecases/inventory/SerialNumberManagement.md's "Serial lifecycle remains
/// independent from Inventory Transactions" rule. When LotId/BatchId are supplied, each is independently
/// validated here (exists, same Company, same Product) - the two genuine cross-aggregate FKs this feature
/// introduces, distinct from the Stock Ledger's own natural-key-only correlation.</summary>
public sealed class CreateSerialCommandHandler(
    ISerialRepository serialRepository,
    ILotRepository lotRepository,
    IBatchRepository batchRepository,
    IProductValidationService productValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateSerialCommand, Guid>
{
    public async Task<Guid> Handle(CreateSerialCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Serial.");

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", "The referenced Product does not exist.");
        }

        var existing = await serialRepository.GetBySerialNumberAsync(companyId, request.ProductId, request.SerialNumber, cancellationToken);
        if (existing is not null)
        {
            throw new BusinessRuleViolationException("SERIAL_ALREADY_EXISTS", $"Serial '{request.SerialNumber}' already exists for this Product.");
        }

        if (request.LotId.HasValue)
        {
            var lot = await lotRepository.GetByIdAsync(request.LotId.Value, cancellationToken)
                ?? throw new EntityNotFoundException("Lot", request.LotId.Value);

            if (lot.CompanyId != companyId)
            {
                throw new EntityNotFoundException("Lot", request.LotId.Value);
            }

            if (lot.ProductId != request.ProductId)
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

            if (batch.ProductId != request.ProductId)
            {
                throw new BusinessRuleViolationException("SERIAL_BATCH_PRODUCT_MISMATCH", "The referenced Batch belongs to a different Product.");
            }
        }

        var serial = SerialAggregate.Create(
            currentUser.TenantId, companyId, request.ProductId, request.SerialNumber, request.LotId, request.BatchId,
            request.Remark, currentUser.UserId);

        serialRepository.Add(serial);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return serial.Id;
    }
}
