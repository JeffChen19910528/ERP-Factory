using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.InvoiceRequests.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using InvoiceRequestAggregate = global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequest;
using InvoiceRequestRepository = global::ERP.Modules.Sales.Domain.InvoiceRequests.IInvoiceRequestRepository;
using SalesOrderLine = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrderLine;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using ShipmentRepository = global::ERP.Modules.Sales.Domain.Shipments.IShipmentRepository;
using ShipmentStatus = global::ERP.Modules.Sales.Domain.Shipments.ShipmentStatus;

namespace ERP.Modules.Sales.Application.InvoiceRequests.Commands.CreateInvoiceRequest;

public sealed record CreateInvoiceRequestCommand(
    string Code,
    Guid SalesOrderId,
    Guid ShipmentId,
    Guid CurrencyId,
    IReadOnlyCollection<InvoiceRequestLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "InvoiceRequest";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateInvoiceRequestCommandValidator : AbstractValidator<CreateInvoiceRequestCommand>
{
    public CreateInvoiceRequestCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.ShipmentId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
        });
    }
}

/// <summary>
/// "Only a Shipped or Delivered Shipment may back an Invoice Request" and "the requested amount/
/// quantity per line must not exceed what was actually shipped for that Sales Order line" - mirrors
/// CreateShipmentCommandHandler's own ceiling check (there: requested vs. ordered, summing prior
/// non-cancelled shipments; here: requested vs. shipped, summing prior non-cancelled invoice requests),
/// replacing "ordered quantity" with "shipped quantity" as the ceiling.
/// </summary>
public sealed class CreateInvoiceRequestCommandHandler(
    InvoiceRequestRepository invoiceRequestRepository,
    SalesOrderRepository salesOrderRepository,
    ShipmentRepository shipmentRepository,
    ICurrencyValidationService currencyValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateInvoiceRequestCommand, Guid>
{
    public async Task<Guid> Handle(CreateInvoiceRequestCommand request, CancellationToken cancellationToken)
    {
        var salesOrder = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        var shipment = await shipmentRepository.GetByIdAsync(request.ShipmentId, cancellationToken)
            ?? throw new EntityNotFoundException("Shipment", request.ShipmentId);

        if (shipment.SalesOrderId != request.SalesOrderId)
        {
            throw new BusinessRuleViolationException("INVOICE_REQUEST_SHIPMENT_MISMATCH", "The Shipment does not belong to the specified Sales Order.");
        }

        if (shipment.Status is not (ShipmentStatus.Shipped or ShipmentStatus.Delivered))
        {
            throw new BusinessRuleViolationException("INVOICE_REQUEST_SHIPMENT_NOT_FULFILLED", "Only a Shipped or Delivered Shipment may back an Invoice Request.");
        }

        var currency = await currencyValidationService.GetAsync(request.CurrencyId, cancellationToken);
        if (!currency.Exists || !currency.IsActive)
        {
            throw new BusinessRuleViolationException("CURRENCY_INVALID", "The Currency must exist and be Active.");
        }

        if (await invoiceRequestRepository.CodeExistsAsync(salesOrder.CompanyId, request.Code, cancellationToken))
        {
            throw new DomainException("INVOICE_REQUEST_CODE_TAKEN", $"Invoice Request code '{request.Code}' already exists in this company.");
        }

        await EnsureLinesDoNotExceedShippedQuantityAsync(salesOrder.Id, salesOrder.Lines, request.Lines, cancellationToken);

        var invoiceRequest = InvoiceRequestAggregate.Create(
            salesOrder.TenantId, salesOrder.CompanyId, request.Code, salesOrder.Id, request.ShipmentId, salesOrder.CustomerId,
            request.CurrencyId, currentUser.UserId);

        foreach (var line in request.Lines)
        {
            invoiceRequest.AddLine(line.SalesOrderLineId, line.ProductId, line.Quantity, line.UnitPrice, currentUser.UserId);
        }

        invoiceRequestRepository.Add(invoiceRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return invoiceRequest.Id;
    }

    /// <summary>Requested quantity per SalesOrderLine, combined with everything already requested by
    /// prior non-cancelled InvoiceRequests for the same order/line, must not exceed the total quantity
    /// actually shipped (across every non-cancelled Shipped/Delivered Shipment) for that line.</summary>
    private async Task EnsureLinesDoNotExceedShippedQuantityAsync(
        Guid salesOrderId,
        IReadOnlyCollection<SalesOrderLine> orderLines,
        IReadOnlyCollection<InvoiceRequestLineInput> requestedLines,
        CancellationToken cancellationToken)
    {
        var shipments = await shipmentRepository.GetBySalesOrderIdAsync(salesOrderId, cancellationToken);
        var shippedByLine = shipments
            .Where(s => s.Status is ShipmentStatus.Shipped or ShipmentStatus.Delivered)
            .SelectMany(s => s.Lines)
            .GroupBy(l => l.SalesOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        var existingInvoiceRequests = await invoiceRequestRepository.GetBySalesOrderIdAsync(salesOrderId, cancellationToken);
        var alreadyRequestedByLine = existingInvoiceRequests
            .Where(r => r.Status != global::ERP.Modules.Sales.Domain.InvoiceRequests.InvoiceRequestStatus.Cancelled)
            .SelectMany(r => r.Lines)
            .GroupBy(l => l.SalesOrderLineId)
            .ToDictionary(g => g.Key, g => g.Sum(l => l.Quantity));

        foreach (var requested in requestedLines)
        {
            _ = orderLines.FirstOrDefault(l => l.Id == requested.SalesOrderLineId)
                ?? throw new EntityNotFoundException("SalesOrderLine", requested.SalesOrderLineId);

            var shippedQuantity = shippedByLine.GetValueOrDefault(requested.SalesOrderLineId);
            var alreadyRequested = alreadyRequestedByLine.GetValueOrDefault(requested.SalesOrderLineId);

            if (alreadyRequested + requested.Quantity > shippedQuantity)
            {
                throw new BusinessRuleViolationException(
                    "INVOICE_REQUEST_QUANTITY_EXCEEDS_SHIPPED",
                    $"Requesting invoicing for {requested.Quantity} of line {requested.SalesOrderLineId} would exceed the shipped quantity ({shippedQuantity}); {alreadyRequested} has already been requested.");
            }
        }
    }
}
