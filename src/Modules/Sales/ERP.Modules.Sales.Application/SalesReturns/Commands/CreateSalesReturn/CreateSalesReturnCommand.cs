using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Sales.Application.Common.Ports;
using ERP.Modules.Sales.Application.SalesReturns.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;
using SalesReturnAggregate = global::ERP.Modules.Sales.Domain.SalesReturns.SalesReturn;
using SalesReturnRepository = global::ERP.Modules.Sales.Domain.SalesReturns.ISalesReturnRepository;

namespace ERP.Modules.Sales.Application.SalesReturns.Commands.CreateSalesReturn;

public sealed record CreateSalesReturnCommand(
    string Code,
    Guid SalesOrderId,
    Guid WarehouseId,
    DateOnly ReturnDate,
    string? Reason,
    IReadOnlyCollection<SalesReturnLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesReturn";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateSalesReturnCommandValidator : AbstractValidator<CreateSalesReturnCommand>
{
    public CreateSalesReturnCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.SalesOrderId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
        });
    }
}

public sealed class CreateSalesReturnCommandHandler(
    SalesReturnRepository salesReturnRepository,
    SalesOrderRepository salesOrderRepository,
    IWarehouseValidationService warehouseValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateSalesReturnCommand, Guid>
{
    public async Task<Guid> Handle(CreateSalesReturnCommand request, CancellationToken cancellationToken)
    {
        var salesOrder = await salesOrderRepository.GetByIdAsync(request.SalesOrderId, cancellationToken)
            ?? throw new EntityNotFoundException("SalesOrder", request.SalesOrderId);

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists || !warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_INVALID", "The Warehouse must exist and be Active.");
        }

        if (await salesReturnRepository.CodeExistsAsync(salesOrder.CompanyId, request.Code, cancellationToken))
        {
            throw new DomainException("SALES_RETURN_CODE_TAKEN", $"Sales Return code '{request.Code}' already exists in this company.");
        }

        var salesReturn = SalesReturnAggregate.Create(
            salesOrder.TenantId, salesOrder.CompanyId, request.Code, salesOrder.Id, salesOrder.CustomerId,
            request.WarehouseId, request.ReturnDate, request.Reason, currentUser.UserId);

        foreach (var line in request.Lines)
        {
            salesReturn.AddLine(line.SalesOrderLineId, line.ProductId, line.Quantity, line.UnitPrice, line.Reason, currentUser.UserId);
        }

        salesReturnRepository.Add(salesReturn);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return salesReturn.Id;
    }
}
