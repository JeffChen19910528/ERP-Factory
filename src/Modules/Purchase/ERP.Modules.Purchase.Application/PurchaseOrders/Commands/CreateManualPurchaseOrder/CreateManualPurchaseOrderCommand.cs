using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPurchaseOrderRepository = global::ERP.Modules.Purchase.Domain.PurchaseOrders.IPurchaseOrderRepository;
using PurchaseOrderAggregate = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrder;
using PurchaseOrderLineInput = global::ERP.Modules.Purchase.Domain.PurchaseOrders.PurchaseOrderLineInput;

namespace ERP.Modules.Purchase.Application.PurchaseOrders.Commands.CreateManualPurchaseOrder;

/// <summary>Hand-entered by the Buyer - there is no source document to derive or validate lines against
/// (BA spec's "Input (Manual Purchase Order)" section).</summary>
public sealed record CreateManualPurchaseOrderLineInput(Guid ProductId, Guid WarehouseId, decimal Quantity, decimal UnitPrice, decimal DiscountPercentage, Guid? TaxProfileId);

public sealed record CreateManualPurchaseOrderCommand(
    Guid SupplierId,
    Guid CurrencyId,
    decimal ExchangeRate,
    DateOnly ExpectedDeliveryDate,
    string? Incoterms,
    string? PaymentTerms,
    string? Remark,
    IReadOnlyCollection<CreateManualPurchaseOrderLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseOrder";
    public string Action => "CreateManual";
    public string? EntityId => null;
}

public sealed class CreateManualPurchaseOrderCommandValidator : AbstractValidator<CreateManualPurchaseOrderCommand>
{
    public CreateManualPurchaseOrderCommandValidator()
    {
        RuleFor(x => x.SupplierId).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.ExchangeRate).GreaterThan(0);
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.WarehouseId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
            line.RuleFor(l => l.UnitPrice).GreaterThanOrEqualTo(0);
            line.RuleFor(l => l.DiscountPercentage).InclusiveBetween(0, 100);
        });
    }
}

/// <summary>
/// No source document to trust - every field is caller-supplied and independently validated: Supplier,
/// Currency, and each line's Product/Warehouse/Tax Profile, mirroring Purchase Request's/RFQ's own
/// direct-entry validation pattern exactly.
/// </summary>
public sealed class CreateManualPurchaseOrderCommandHandler(
    IPurchaseOrderRepository purchaseOrderRepository,
    ISupplierValidationService supplierValidationService,
    ICurrencyValidationService currencyValidationService,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    ITaxProfileService taxProfileService,
    IPurchaseOrderNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateManualPurchaseOrderCommand, Guid>
{
    public async Task<Guid> Handle(CreateManualPurchaseOrderCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Purchase Order.");

        var supplier = await supplierValidationService.GetAsync(request.SupplierId, cancellationToken);
        if (!supplier.Exists)
        {
            throw new DomainException("SUPPLIER_NOT_FOUND", "The referenced Supplier does not exist.");
        }

        if (!supplier.IsActive)
        {
            throw new BusinessRuleViolationException("SUPPLIER_NOT_ACTIVE", "Supplier must be Active.");
        }

        var currency = await currencyValidationService.GetAsync(request.CurrencyId, cancellationToken);
        if (!currency.Exists)
        {
            throw new DomainException("CURRENCY_NOT_FOUND", "The referenced Currency does not exist.");
        }

        if (!currency.IsActive)
        {
            throw new BusinessRuleViolationException("CURRENCY_NOT_ACTIVE", "Currency must be Active.");
        }

        foreach (var line in request.Lines)
        {
            var product = await productValidationService.GetAsync(line.ProductId, cancellationToken);
            if (!product.Exists)
            {
                throw new DomainException("PRODUCT_NOT_FOUND", $"The referenced Product '{line.ProductId}' does not exist.");
            }

            if (!product.IsActive)
            {
                throw new BusinessRuleViolationException("PRODUCT_NOT_ACTIVE", $"Product '{line.ProductId}' must be Active.");
            }

            if (!product.IsPurchasable)
            {
                throw new BusinessRuleViolationException("PRODUCT_NOT_PURCHASABLE", $"Product '{line.ProductId}' is not purchasable.");
            }

            var warehouse = await warehouseValidationService.GetAsync(line.WarehouseId, cancellationToken);
            if (!warehouse.Exists)
            {
                throw new DomainException("WAREHOUSE_NOT_FOUND", $"The referenced Warehouse '{line.WarehouseId}' does not exist.");
            }

            if (!warehouse.IsActive)
            {
                throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", $"Warehouse '{line.WarehouseId}' must be Active.");
            }

            if (line.TaxProfileId.HasValue)
            {
                var taxProfile = await taxProfileService.GetAsync(line.TaxProfileId.Value, cancellationToken);
                if (!taxProfile.Exists)
                {
                    throw new DomainException("TAX_PROFILE_NOT_FOUND", $"The referenced Tax Profile '{line.TaxProfileId}' does not exist.");
                }

                if (!taxProfile.IsActive)
                {
                    throw new BusinessRuleViolationException("TAX_PROFILE_NOT_ACTIVE", $"Tax Profile '{line.TaxProfileId}' must be Active.");
                }
            }
        }

        var code = await numberGenerator.NextAsync(companyId, cancellationToken);

        var lines = request.Lines
            .Select(l => new PurchaseOrderLineInput(null, l.ProductId, l.WarehouseId, l.Quantity, l.UnitPrice, l.DiscountPercentage, l.TaxProfileId))
            .ToArray();

        var order = PurchaseOrderAggregate.Create(
            currentUser.TenantId, companyId, code, sourceSupplierQuotationId: null, request.SupplierId, currentUser.UserId,
            currentUser.UserName, request.CurrencyId, request.ExchangeRate, request.ExpectedDeliveryDate, request.Incoterms,
            request.PaymentTerms, request.Remark, lines, currentUser.UserId);

        purchaseOrderRepository.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return order.Id;
    }
}
