using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.SalesOrders.Dtos;
using ERP.Modules.Sales.Application.SalesOrders.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrders.Commands.AddSalesOrderLine;

/// <summary>Backs the frontend's Edit page - a Draft Sales Order can have lines added one at a time
/// (mirrors CreateSalesOrderCommand's per-line resolution via the shared SalesOrderLineResolver, so
/// Product/PriceList/Discount/Tax rules cannot drift between Create and Edit).</summary>
public sealed record AddSalesOrderLineCommand(Guid SalesOrderId, SalesOrderLineInput Line) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "AddLine";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class AddSalesOrderLineCommandValidator : AbstractValidator<AddSalesOrderLineCommand>
{
    public AddSalesOrderLineCommandValidator()
    {
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.Line.Quantity).GreaterThan(0);
        RuleFor(x => x.Line.UnitPrice).GreaterThanOrEqualTo(0).When(x => x.Line.UnitPrice.HasValue);
        RuleFor(x => x.Line.DiscountPercentage).InclusiveBetween(0, 100);
    }
}

public sealed class AddSalesOrderLineCommandHandler(
    SalesOrderRepository salesOrderRepository,
    ICustomerValidationService customerValidationService,
    SalesOrderLineResolver lineResolver,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddSalesOrderLineCommand>
{
    public async Task Handle(AddSalesOrderLineCommand request, CancellationToken cancellationToken)
    {
        var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        var customer = await customerValidationService.GetAsync(order.CustomerId, cancellationToken);

        await lineResolver.AddResolvedLineAsync(order, request.Line, customer.Category, currentUser.UserId, cancellationToken);

        salesOrderRepository.Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
