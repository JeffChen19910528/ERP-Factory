using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.Shipments.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using SalesOrderStatus = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrderStatus;
using ShipmentAggregate = global::ERP.Modules.Sales.Domain.Shipments.Shipment;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;
using ShipmentStatus = global::ERP.Modules.Sales.Domain.Shipments.ShipmentStatus;
using SalesOrderLine = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrderLine;

namespace ERP.Modules.Sales.Application.Shipments.Commands.CreateShipment;

/// <summary>
/// "Only approved and reserved Sales Orders may create Shipment." Created directly against a Sales
/// Order rather than requiring the existing ShipmentRequest aggregate first - this feature's own
/// requirements name the Sales Order as the sole precondition. Supports Partial/Multiple Shipment: a
/// line's requested quantity is validated against how much of that SalesOrderLine has already been
/// covered by every other non-Cancelled Shipment for the same order, not the line's full ordered
/// quantity.
/// </summary>
public sealed record CreateShipmentCommand(
    string Code,
    Guid SalesOrderId,
    Guid WarehouseId,
    string? Remark,
    IReadOnlyCollection<ShipmentLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "Shipment";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateShipmentCommandValidator : AbstractValidator<CreateShipmentCommand>
{
    public CreateShipmentCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line => line.RuleFor(l => l.Quantity).GreaterThan(0));
    }
}

public sealed class CreateShipmentCommandHandler(
    ShipmentRepository shipmentRepository,
    SalesOrderRepository salesOrderRepository,
    IWarehouseValidationService warehouseValidationService,
    IInventoryReservationValidationService reservationValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateShipmentCommand, Guid>
{
    private const string ReservationSourceModule = "Sales.SalesOrder";

    public async Task<Guid> Handle(CreateShipmentCommand request, CancellationToken cancellationToken)
    {
        var salesOrder = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        if (salesOrder.Status != SalesOrderStatus.Approved)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_NOT_APPROVED", "Only an Approved Sales Order can be shipped.");
        }

        var reservation = await reservationValidationService.GetBySourceAsync(ReservationSourceModule, salesOrder.Id.ToString(), cancellationToken);
        if (!reservation.Exists || reservation.Status is not ("Reserved" or "PartiallyReserved"))
        {
            throw new BusinessRuleViolationException("SALES_ORDER_NOT_RESERVED", "A Shipment can only be created once the Sales Order's Inventory Reservation is Reserved or Partially Reserved.");
        }

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists || !warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_INVALID", "The Warehouse must exist and be Active.");
        }

        if (await shipmentRepository.CodeExistsAsync(salesOrder.CompanyId, request.Code, cancellationToken))
        {
            throw new DomainException("SHIPMENT_CODE_TAKEN", $"Shipment code '{request.Code}' already exists in this company.");
        }

        await EnsureLinesDoNotExceedOrderedQuantityAsync(salesOrder.Id, salesOrder.Lines, request.Lines, cancellationToken);

        var shipment = ShipmentAggregate.Create(
            salesOrder.TenantId, salesOrder.CompanyId, request.Code, salesOrder.Id, request.WarehouseId, request.Remark, currentUser.UserId);

        foreach (var line in request.Lines)
        {
            shipment.AddLine(line.SalesOrderLineId, line.ProductId, line.Quantity, currentUser.UserId);
        }

        shipmentRepository.Add(shipment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return shipment.Id;
    }

    /// <summary>"Support Partial Shipment / Multiple Shipments": a SalesOrderLine may be covered by
    /// several Shipments over time - reject only if this new Shipment's requested quantity, combined
    /// with everything already shipped (Cancelled shipments excluded) for the same line, would exceed
    /// what was actually ordered.</summary>
    private async Task EnsureLinesDoNotExceedOrderedQuantityAsync(
        Guid salesOrderId,
        IReadOnlyCollection<SalesOrderLine> orderLines,
        IReadOnlyCollection<ShipmentLineInput> requestedLines,
        CancellationToken cancellationToken)
    {
        var existingShipments = await shipmentRepository.GetBySalesOrderIdAsync(salesOrderId, cancellationToken);
        var alreadyShippedByLine = existingShipments
            .Where(s => s.Status != ShipmentStatus.Cancelled)
            .SelectMany(s => s.Lines)
            .GroupBy(l => l.SalesOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        foreach (var requested in requestedLines)
        {
            var orderLine = orderLines.FirstOrDefault(l => l.Id == requested.SalesOrderLineId)
                ?? throw new EntityNotFoundException("SalesOrderLine", requested.SalesOrderLineId);

            var alreadyShipped = alreadyShippedByLine.GetValueOrDefault(requested.SalesOrderLineId);

            if (alreadyShipped + requested.Quantity > orderLine.Quantity)
            {
                throw new BusinessRuleViolationException(
                    "SHIPMENT_QUANTITY_EXCEEDS_ORDERED",
                    $"Shipping {requested.Quantity} of line {requested.SalesOrderLineId} would exceed the ordered quantity ({orderLine.Quantity}); {alreadyShipped} has already been shipped.");
            }
        }
    }
}
