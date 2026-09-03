using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.StockAdjustments.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using StockAdjustmentAggregate = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustment;
using StockAdjustmentDirection = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustmentDirection;
using StockAdjustmentLineInput = global::ERP.Modules.Inventory.Domain.StockAdjustments.StockAdjustmentLineInput;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;

namespace ERP.Modules.Inventory.Application.StockAdjustments.Commands.CreateStockAdjustment;

public sealed record CreateStockAdjustmentLineInput(
    Guid ProductId, Guid WarehouseId, string? LotNumber, string? BatchNumber, StockAdjustmentDirection Direction,
    decimal Quantity, string? Remark);

public sealed record CreateStockAdjustmentCommand(
    string Reason, string? ReferenceDocumentType, Guid? ReferenceDocumentId, string? Remark,
    IReadOnlyCollection<CreateStockAdjustmentLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockAdjustment";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateStockAdjustmentCommandValidator : AbstractValidator<CreateStockAdjustmentCommand>
{
    public CreateStockAdjustmentCommandValidator()
    {
        RuleFor(x => x.Reason).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line =>
        {
            line.RuleFor(l => l.ProductId).NotEmpty();
            line.RuleFor(l => l.WarehouseId).NotEmpty();
            line.RuleFor(l => l.Quantity).GreaterThan(0);
        });
    }
}

public sealed class CreateStockAdjustmentCommandHandler(
    IStockAdjustmentRepository adjustmentRepository,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    IStockAdjustmentNumberGenerator numberGenerator,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateStockAdjustmentCommand, Guid>
{
    public async Task<Guid> Handle(CreateStockAdjustmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Stock Adjustment.");

        var lines = new List<StockAdjustmentLineInput>();
        foreach (var line in request.Lines)
        {
            var product = await productValidationService.GetAsync(line.ProductId, cancellationToken);
            if (!product.Exists)
            {
                throw new DomainException("PRODUCT_NOT_FOUND", $"Product '{line.ProductId}' does not exist.");
            }

            var warehouse = await warehouseValidationService.GetAsync(line.WarehouseId, cancellationToken);
            if (!warehouse.Exists)
            {
                throw new DomainException("WAREHOUSE_NOT_FOUND", $"Warehouse '{line.WarehouseId}' does not exist.");
            }

            if (!warehouse.IsActive)
            {
                throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "Warehouse must be Active to adjust stock in.");
            }

            lines.Add(new StockAdjustmentLineInput(line.ProductId, line.WarehouseId, line.LotNumber, line.BatchNumber, line.Direction, line.Quantity, line.Remark));
        }

        var code = await numberGenerator.NextAsync(companyId, cancellationToken);

        var adjustment = StockAdjustmentAggregate.Create(
            currentUser.TenantId, companyId, code, request.Reason, request.ReferenceDocumentType, request.ReferenceDocumentId,
            currentUser.UserId, currentUser.UserName, request.Remark, lines, currentUser.UserId);

        adjustmentRepository.Add(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return adjustment.Id;
    }
}
