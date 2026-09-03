using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using StockItemAggregate = global::ERP.Modules.Inventory.Domain.Stock.StockItem;
using IStockItemRepository = global::ERP.Modules.Inventory.Domain.Stock.IStockItemRepository;

namespace ERP.Modules.Inventory.Application.Stock.Commands.ReceiveStock;

/// <summary>
/// Minimal "receive stock" entry point so a reservation has real stock to allocate against - a
/// placeholder for the real Goods Receipt workflow a future Purchase/Manufacturing integration would
/// drive (out of scope for this feature - see the module README's Known Deviations).
/// </summary>
public sealed record ReceiveStockCommand(
    Guid ProductId, Guid WarehouseId, string? LotNumber, string? BatchNumber, DateOnly? ExpirationDate,
    DateOnly ReceivedDate, decimal Quantity) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockItem";
    public string Action => "Receive";
    public string? EntityId => null;
}

public sealed class ReceiveStockCommandValidator : AbstractValidator<ReceiveStockCommand>
{
    public ReceiveStockCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class ReceiveStockCommandHandler(
    IStockItemRepository stockItemRepository,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ReceiveStockCommand, Guid>
{
    public async Task<Guid> Handle(ReceiveStockCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to receive stock.");

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", "The referenced Product does not exist.");
        }

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        var stockItem = StockItemAggregate.Receive(
            currentUser.TenantId, companyId, request.ProductId, request.WarehouseId, request.LotNumber, request.BatchNumber,
            request.ExpirationDate, request.ReceivedDate, request.Quantity, currentUser.UserId);

        stockItemRepository.Add(stockItem);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return stockItem.Id;
    }
}
