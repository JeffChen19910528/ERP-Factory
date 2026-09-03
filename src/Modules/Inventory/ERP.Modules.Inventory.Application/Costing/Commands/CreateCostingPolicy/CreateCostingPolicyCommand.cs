using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Domain.Costing;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CostingPolicyAggregate = global::ERP.Modules.Inventory.Domain.Costing.CostingPolicy;
using ICostingPolicyRepository = global::ERP.Modules.Inventory.Domain.Costing.ICostingPolicyRepository;

namespace ERP.Modules.Inventory.Application.Costing.Commands.CreateCostingPolicy;

public sealed record CreateCostingPolicyCommand(
    Guid ProductId, Guid WarehouseId, CostingMethod Method, decimal? StandardCost, Guid? CurrencyId = null) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "CostingPolicy";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCostingPolicyCommandValidator : AbstractValidator<CreateCostingPolicyCommand>
{
    public CreateCostingPolicyCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.StandardCost).GreaterThanOrEqualTo(0).When(x => x.StandardCost.HasValue);
    }
}

/// <summary>Exactly one CostingPolicy may exist per (CompanyId, ProductId, WarehouseId) - enforced here and
/// by the aggregate's own unique index.</summary>
public sealed class CreateCostingPolicyCommandHandler(
    ICostingPolicyRepository costingPolicyRepository,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    ICurrencyValidationService currencyValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCostingPolicyCommand, Guid>
{
    public async Task<Guid> Handle(CreateCostingPolicyCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Costing Policy.");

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

        if (request.CurrencyId.HasValue)
        {
            var currency = await currencyValidationService.GetAsync(request.CurrencyId.Value, cancellationToken);
            if (!currency.Exists)
            {
                throw new DomainException("CURRENCY_NOT_FOUND", "The referenced Currency does not exist.");
            }
        }

        var existing = await costingPolicyRepository.GetByProductWarehouseAsync(companyId, request.ProductId, request.WarehouseId, cancellationToken);
        if (existing is not null)
        {
            throw new BusinessRuleViolationException(
                "COSTING_POLICY_ALREADY_EXISTS", "A Costing Policy already exists for this Product/Warehouse.");
        }

        var policy = CostingPolicyAggregate.Create(
            currentUser.TenantId, companyId, request.ProductId, request.WarehouseId, request.Method, request.StandardCost,
            currentUser.UserId, request.CurrencyId);

        costingPolicyRepository.Add(policy);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return policy.Id;
    }
}
