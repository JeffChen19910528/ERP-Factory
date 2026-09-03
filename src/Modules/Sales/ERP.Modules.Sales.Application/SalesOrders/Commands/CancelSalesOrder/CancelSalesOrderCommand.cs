using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrders.Commands.CancelSalesOrder;

public sealed record CancelSalesOrderCommand(Guid SalesOrderId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "Cancel";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class CancelSalesOrderCommandValidator : AbstractValidator<CancelSalesOrderCommand>
{
    public CancelSalesOrderCommandValidator() => RuleFor(x => x.SalesOrderId).NotEmpty();
}

public sealed class CancelSalesOrderCommandHandler(
    SalesOrderRepository salesOrderRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelSalesOrderCommand>
{
    public async Task Handle(CancelSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        order.Cancel(currentUser.UserId);
        salesOrderRepository.Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
