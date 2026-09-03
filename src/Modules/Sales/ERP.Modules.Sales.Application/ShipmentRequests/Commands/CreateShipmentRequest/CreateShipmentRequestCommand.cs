using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.ShipmentRequests.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using SalesOrderStatus = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrderStatus;
using ShipmentRequestAggregate = global::ERP.Modules.Sales.Domain.ShipmentRequests.ShipmentRequest;
using ShipmentRequestRepository = global::ERP.Modules.Sales.Domain.ShipmentRequests.IShipmentRequestRepository;

namespace ERP.Modules.Sales.Application.ShipmentRequests.Commands.CreateShipmentRequest;

/// <summary>
/// A ShipmentRequest may only be raised against an Approved SalesOrder
/// (sales-domain-knowledge.md: "Sales Order reserves inventory... may generate shipment").
/// </summary>
public sealed record CreateShipmentRequestCommand(
    string Code,
    Guid SalesOrderId,
    Guid WarehouseId,
    DateOnly RequestedShipDate,
    string? Remark,
    IReadOnlyCollection<ShipmentRequestLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "ShipmentRequest";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateShipmentRequestCommandValidator : AbstractValidator<CreateShipmentRequestCommand>
{
    public CreateShipmentRequestCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line => line.RuleFor(l => l.Quantity).GreaterThan(0));
    }
}

public sealed class CreateShipmentRequestCommandHandler(
    ShipmentRequestRepository shipmentRequestRepository,
    SalesOrderRepository salesOrderRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateShipmentRequestCommand, Guid>
{
    public async Task<Guid> Handle(CreateShipmentRequestCommand request, CancellationToken cancellationToken)
    {
        var salesOrder = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        if (salesOrder.Status != SalesOrderStatus.Approved)
        {
            throw new BusinessRuleViolationException("SALES_ORDER_NOT_APPROVED", "Only an Approved Sales Order can generate a Shipment Request.");
        }

        if (await shipmentRequestRepository.CodeExistsAsync(salesOrder.CompanyId, request.Code, cancellationToken))
        {
            throw new DomainException("SHIPMENT_REQUEST_CODE_TAKEN", $"Shipment Request code '{request.Code}' already exists in this company.");
        }

        var shipmentRequest = ShipmentRequestAggregate.Create(
            salesOrder.TenantId, salesOrder.CompanyId, request.Code, salesOrder.Id, request.WarehouseId,
            request.RequestedShipDate, request.Remark, currentUser.UserId);

        foreach (var line in request.Lines)
        {
            shipmentRequest.AddLine(line.SalesOrderLineId, line.ProductId, line.Quantity, currentUser.UserId);
        }

        shipmentRequest.Request(currentUser.UserId);
        shipmentRequestRepository.Add(shipmentRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return shipmentRequest.Id;
    }
}
