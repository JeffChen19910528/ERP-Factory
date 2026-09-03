using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.StockTransfers.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using StockTransferAggregate = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransfer;
using StockTransferLineInput = global::ERP.Modules.Inventory.Domain.StockTransfers.StockTransferLineInput;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;

namespace ERP.Modules.Inventory.Application.StockTransfers.Commands.CreateStockTransfer;

public sealed record CreateStockTransferLineInput(
    Guid ProductId, string? LotNumber, string? BatchNumber, string? SourceZoneCode, string? DestinationZoneCode,
    decimal Quantity, string? Remark);

public sealed record CreateStockTransferCommand(
    Guid SourceWarehouseId, Guid DestinationWarehouseId, string TransferReason, DateOnly TransferDate, string? Remark,
    IReadOnlyCollection<CreateStockTransferLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockTransfer";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateStockTransferCommandValidator : AbstractValidator<CreateStockTransferCommand>
{
    public CreateStockTransferCommandValidator()
    {
        RuleFor(x => x.SourceWarehouseId).NotEmpty();
        RuleFor(x => x.DestinationWarehouseId).NotEmpty();
        RuleFor(x => x.TransferReason).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

public sealed class CreateStockTransferCommandHandler(
    IStockTransferRepository transferRepository,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    IStockTransferNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateStockTransferCommand, Guid>
{
    public async Task<Guid> Handle(CreateStockTransferCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Stock Transfer.");

        var sourceWarehouse = await warehouseValidationService.GetAsync(request.SourceWarehouseId, cancellationToken);
        if (!sourceWarehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Source Warehouse does not exist.");
        }

        if (!sourceWarehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "Source Warehouse must be Active to transfer stock out of.");
        }

        var destinationWarehouse = await warehouseValidationService.GetAsync(request.DestinationWarehouseId, cancellationToken);
        if (!destinationWarehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Destination Warehouse does not exist.");
        }

        if (!destinationWarehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "Destination Warehouse must be Active to transfer stock into.");
        }

        var lines = new List<StockTransferLineInput>();
        foreach (var line in request.Lines)
        {
            var product = await productValidationService.GetAsync(line.ProductId, cancellationToken);
            if (!product.Exists)
            {
                throw new DomainException("PRODUCT_NOT_FOUND", $"Product '{line.ProductId}' does not exist.");
            }

            lines.Add(new StockTransferLineInput(line.ProductId, line.LotNumber, line.BatchNumber, line.SourceZoneCode, line.DestinationZoneCode, line.Quantity, line.Remark));
        }

        var code = await numberGenerator.NextAsync(companyId, cancellationToken);

        var transfer = StockTransferAggregate.Create(
            currentUser.TenantId, companyId, code, request.SourceWarehouseId, request.DestinationWarehouseId,
            request.TransferReason, request.TransferDate, currentUser.UserId, currentUser.UserName, request.Remark,
            lines, currentUser.UserId);

        transferRepository.Add(transfer);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return transfer.Id;
    }
}
