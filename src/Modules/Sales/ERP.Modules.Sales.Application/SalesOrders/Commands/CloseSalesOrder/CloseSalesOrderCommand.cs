using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrders.Commands.CloseSalesOrder;

public sealed record CloseSalesOrderCommand(Guid SalesOrderId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "Close";
    public string? EntityId => SalesOrderId.ToString();
}

public sealed class CloseSalesOrderCommandValidator : AbstractValidator<CloseSalesOrderCommand>
{
    public CloseSalesOrderCommandValidator() => RuleFor(x => x.SalesOrderId).NotEmpty();
}

public sealed class CloseSalesOrderCommandHandler(
    SalesOrderRepository salesOrderRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CloseSalesOrderCommand>
{
    public async Task Handle(CloseSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        order.Close(currentUser.UserId);
        salesOrderRepository.Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
