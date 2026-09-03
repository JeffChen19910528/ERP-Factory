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
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.SalesOrders.Commands.CreateSalesOrder;

/// <summary>
/// Implements docs/specifications/usecases/sales/CreateSalesOrder.md's Preconditions/Business Rules/
/// Validation sections and docs/metadata/document-types/sales-order.metadata.md's Currency/Customer/
/// Product/Pricing/Discount/Tax Rules: Customer (Exists/Active), Warehouse (Exists/Active), Currency
/// (Exists/Active), and every line's Product (Exists/Active/Saleable) are validated via the owning
/// modules' public REST APIs; UnitPrice is resolved from the order's PriceList when not supplied
/// explicitly (SalesPricingService); discount ceilings are enforced (DiscountPolicyEvaluator); tax is
/// calculated per line once a TaxProfileId is given (TaxCalculationService via ITaxProfileService).
/// The Order Number is generated automatically (ISalesOrderNumberService) - Code is not caller input.
/// </summary>
public sealed record CreateSalesOrderCommand(
    Guid CustomerId,
    Guid WarehouseId,
    Guid CurrencyId,
    Guid? PriceListId,
    decimal ExchangeRate,
    DateOnly OrderDate,
    DateOnly DeliveryDate,
    Guid? SalespersonId,
    Guid? DepartmentId,
    Guid? ProjectId,
    decimal DocumentDiscountPercentage,
    string? Remark,
    IReadOnlyCollection<SalesOrderLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Sales";
    public string EntityName => "SalesOrder";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateSalesOrderCommandValidator : AbstractValidator<CreateSalesOrderCommand>
{
    public CreateSalesOrderCommandValidator()
    {
        RuleFor(x => x.CustomerId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x.DeliveryDate).GreaterThanOrEqualTo(x => x.OrderDate);
        RuleFor(x => x.DocumentDiscountPercentage).InclusiveBetween(0, 100);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0).When(l => l.UnitPrice.HasValue);
            line.RuleFor(l => l.DiscountPercentage).InclusiveBetween(0, 100);
        });
    }
}

public sealed class CreateSalesOrderCommandHandler(
    SalesOrderRepository salesOrderRepository,
    ICustomerValidationService customerValidationService,
    IWarehouseValidationService warehouseValidationService,
    ICurrencyValidationService currencyValidationService,
    ISalesOrderNumberService salesOrderNumberService,
    SalesOrderLineResolver lineResolver,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateSalesOrderCommand, Guid>
{
    public async Task<Guid> Handle(CreateSalesOrderCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Sales Order.");

        var customer = await customerValidationService.GetAsync(request.CustomerId, cancellationToken);
        if (!customer.Exists)
        {
            throw new DomainException("CUSTOMER_NOT_FOUND", "The referenced Customer does not exist.");
        }

        if (!customer.IsActive)
        {
            throw new BusinessRuleViolationException("CUSTOMER_NOT_ACTIVE", "Customer must be Active to create a Sales Order.");
        }

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        if (!warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "Warehouse must be Active.");
        }

        var currency = await currencyValidationService.GetAsync(request.CurrencyId, cancellationToken);
        if (!currency.Exists)
        {
            throw new DomainException("CURRENCY_NOT_FOUND", "The referenced Currency does not exist.");
        }

        if (!currency.IsActive)
        {
            throw new BusinessRuleViolationException("CURRENCY_NOT_ACTIVE", "Currency must be enabled.");
        }

        var code = await salesOrderNumberService.NextAsync(companyId, request.OrderDate, cancellationToken);

        var order = SalesOrderAggregate.Create(
            currentUser.TenantId, companyId, code, request.CustomerId, request.WarehouseId, request.CurrencyId,
            request.PriceListId, request.ExchangeRate, request.OrderDate, request.DeliveryDate, request.SalespersonId,
            request.DepartmentId, request.ProjectId, null, request.Remark, currentUser.UserId);

        if (request.DocumentDiscountPercentage > 0)
        {
            order.SetDocumentDiscount(request.DocumentDiscountPercentage, currentUser.UserId);
        }

        foreach (var line in request.Lines)
        {
            await lineResolver.AddResolvedLineAsync(order, line, customer.Category, currentUser.UserId, cancellationToken);
        }

        order.ConfirmCreated();
        salesOrderRepository.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return order.Id;
    }
}
