using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsReceipt;

/// <summary>
/// The production-ready Receipt posting path this feature delivers - unlike the pre-existing
/// ReceiveStockCommand (an unreferenced administrative escape hatch), a Goods Receipt must always be
/// traceable to a source document (ReferenceType/ReferenceId), and is idempotent by that reference (see
/// IInventoryPostingService.PostReceiptAsync). Purchase's own future Goods Receipt feature will call this
/// capability through this module's public REST API - never through a shared library or direct repository
/// reference (module-boundary-standard.md).
/// </summary>
public sealed record PostGoodsReceiptCommand(
    Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber, string? BatchNumber,
    DateOnly? ExpirationDate, DateOnly TransactionDate, string ReferenceType, Guid ReferenceId,
    string? Remark, IReadOnlyCollection<string>? SerialNumbers = null, decimal? UnitCost = null) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "InventoryTransaction";
    public string Action => "PostGoodsReceipt";
    public string? EntityId => null;
}

public sealed class PostGoodsReceiptCommandValidator : AbstractValidator<PostGoodsReceiptCommand>
{
    public PostGoodsReceiptCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.ReferenceType).NotEmpty();
        RuleFor(x => x.ReferenceId).NotEmpty();
    }
}

public sealed class PostGoodsReceiptCommandHandler(
    IInventoryPostingService postingService,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    ICurrentUserContext currentUser) : IRequestHandler<PostGoodsReceiptCommand, Guid>
{
    public async Task<Guid> Handle(PostGoodsReceiptCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to post a Goods Receipt.");

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", "The referenced Product does not exist.");
        }

        if (!product.IsActive)
        {
            throw new BusinessRuleViolationException("PRODUCT_NOT_ACTIVE", "Product must be Active to receive stock against.");
        }

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        if (!warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "Warehouse must be Active to receive stock into.");
        }

        return await postingService.PostReceiptAsync(
            new PostReceiptRequest(
                currentUser.TenantId, companyId, request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber,
                request.BatchNumber, request.ExpirationDate, request.TransactionDate, request.ReferenceType, request.ReferenceId,
                request.Remark, currentUser.UserId, request.SerialNumbers, request.UnitCost),
            cancellationToken);
    }
}
