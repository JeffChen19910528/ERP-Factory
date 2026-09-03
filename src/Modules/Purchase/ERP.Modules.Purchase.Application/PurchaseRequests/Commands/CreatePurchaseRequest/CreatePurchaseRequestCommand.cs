using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.PurchaseRequests.Dtos;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PurchaseRequestAggregate = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequest;
using PurchaseRequestPriority = global::ERP.Modules.Purchase.Domain.PurchaseRequests.PurchaseRequestPriority;
using PurchaseRequestRepository = global::ERP.Modules.Purchase.Domain.PurchaseRequests.IPurchaseRequestRepository;

namespace ERP.Modules.Purchase.Application.PurchaseRequests.Commands.CreatePurchaseRequest;

public sealed record CreatePurchaseRequestCommand(
    string Code,
    Guid DepartmentId,
    PurchaseRequestPriority Priority,
    DateOnly RequiredDate,
    string? CostCenter,
    string? BudgetReference,
    string? Remark,
    IReadOnlyCollection<PurchaseRequestLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Purchase";
    public string EntityName => "PurchaseRequest";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreatePurchaseRequestCommandValidator : AbstractValidator<CreatePurchaseRequestCommand>
{
    public CreatePurchaseRequestCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.WarehouseId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

public sealed class CreatePurchaseRequestCommandHandler(
    PurchaseRequestRepository purchaseRequestRepository,
    IDepartmentValidationService departmentValidationService,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreatePurchaseRequestCommand, Guid>
{
    public async Task<Guid> Handle(CreatePurchaseRequestCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Purchase Request.");

        if (await purchaseRequestRepository.CodeExistsAsync(companyId, request.Code, cancellationToken))
        {
            throw new DomainException("PURCHASE_REQUEST_CODE_TAKEN", $"Purchase Request code '{request.Code}' already exists in this company.");
        }

        var department = await departmentValidationService.GetAsync(request.DepartmentId, cancellationToken);
        if (!department.Exists)
        {
            throw new DomainException("DEPARTMENT_NOT_FOUND", "The referenced Department does not exist.");
        }

        if (!department.IsActive)
        {
            throw new BusinessRuleViolationException("DEPARTMENT_NOT_ACTIVE", "Department must be Active to create a Purchase Request.");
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
                throw new BusinessRuleViolationException("PRODUCT_NOT_ACTIVE", $"Product '{line.ProductId}' must be Active to be requested.");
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
        }

        var purchaseRequest = PurchaseRequestAggregate.Create(
            currentUser.TenantId, companyId, request.Code, request.DepartmentId, currentUser.UserId, currentUser.UserName,
            request.Priority, request.RequiredDate, DateOnly.FromDateTime(DateTime.UtcNow), request.CostCenter,
            request.BudgetReference, request.Remark, currentUser.UserId);

        foreach (var line in request.Lines)
        {
            purchaseRequest.AddLine(line.ProductId, line.Description, line.Quantity, line.WarehouseId, line.Remark, currentUser.UserId);
        }

        purchaseRequestRepository.Add(purchaseRequest);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return purchaseRequest.Id;
    }
}
