using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BatchAggregate = global::ERP.Modules.Inventory.Domain.Batches.Batch;
using IBatchRepository = global::ERP.Modules.Inventory.Domain.Batches.IBatchRepository;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Batches.Commands.CreateBatch;

public sealed record CreateBatchCommand(
    Guid ProductId, string BatchNumber, Guid? LotId, DateOnly? ManufacturingDate, DateOnly? ExpirationDate,
    string? SupplierBatchNumber, string? Remark) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Batch";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateBatchCommandValidator : AbstractValidator<CreateBatchCommand>
{
    public CreateBatchCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.BatchNumber).NotEmpty();
    }
}

/// <summary>Batch Creation never touches StockItem/InventoryTransaction - see
/// docs/specifications/usecases/inventory/BatchManagement.md's "Batch lifecycle remains independent from
/// Inventory Transactions" rule. When LotId is supplied, it is validated here (exists, same Company, same
/// Product) - the one genuine cross-aggregate FK this feature introduces, distinct from the Stock Ledger's
/// own natural-key-only correlation.</summary>
public sealed class CreateBatchCommandHandler(
    IBatchRepository batchRepository,
    ILotRepository lotRepository,
    IProductValidationService productValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateBatchCommand, Guid>
{
    public async Task<Guid> Handle(CreateBatchCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Batch.");

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", "The referenced Product does not exist.");
        }

        var existing = await batchRepository.GetByBatchNumberAsync(companyId, request.ProductId, request.BatchNumber, cancellationToken);
        if (existing is not null)
        {
            throw new BusinessRuleViolationException("BATCH_ALREADY_EXISTS", $"Batch '{request.BatchNumber}' already exists for this Product.");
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
                throw new BusinessRuleViolationException("BATCH_LOT_PRODUCT_MISMATCH", "The referenced Lot belongs to a different Product.");
            }
        }

        var batch = BatchAggregate.Create(
            currentUser.TenantId, companyId, request.ProductId, request.BatchNumber, request.LotId, request.ManufacturingDate,
            request.ExpirationDate, request.SupplierBatchNumber, request.Remark, currentUser.UserId);

        batchRepository.Add(batch);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return batch.Id;
    }
}
