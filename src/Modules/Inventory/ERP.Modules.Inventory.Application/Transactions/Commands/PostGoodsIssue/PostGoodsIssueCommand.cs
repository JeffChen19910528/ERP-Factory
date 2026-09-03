using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Transactions.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Inventory.Application.Transactions.Commands.PostGoodsIssue;

/// <summary>
/// The production-ready Issue posting path activated for Purchase Return's own "Return shall create
/// Inventory Issue transactions" requirement (see docs/specifications/usecases/purchase/PurchaseReturn.md)
/// - mirrors PostGoodsReceiptCommand exactly. A Goods Issue must always be traceable to a source document
/// (ReferenceType/ReferenceId), and is idempotent by that reference (see
/// IInventoryPostingService.PostIssueAsync).
/// </summary>
public sealed record PostGoodsIssueCommand(
    Guid ProductId, Guid WarehouseId, decimal Quantity, string? LotNumber, DateOnly TransactionDate,
    string ReferenceType, Guid ReferenceId, string? Remark, string? BatchNumber = null,
    IReadOnlyCollection<string>? SerialNumbers = null) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "InventoryTransaction";
    public string Action => "PostGoodsIssue";
    public string? EntityId => null;
}

public sealed class PostGoodsIssueCommandValidator : AbstractValidator<PostGoodsIssueCommand>
{
    public PostGoodsIssueCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.ReferenceType).NotEmpty();
        RuleFor(x => x.ReferenceId).NotEmpty();
    }
}

public sealed class PostGoodsIssueCommandHandler(
    IInventoryPostingService postingService,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    ICurrentUserContext currentUser) : IRequestHandler<PostGoodsIssueCommand, Guid>
{
    public async Task<Guid> Handle(PostGoodsIssueCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to post a Goods Issue.");

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", "The referenced Product does not exist.");
        }

        if (!product.IsActive)
        {
            throw new BusinessRuleViolationException("PRODUCT_NOT_ACTIVE", "Product must be Active to issue stock from.");
        }

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        if (!warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "Warehouse must be Active to issue stock from.");
        }

        return await postingService.PostIssueAsync(
            new PostIssueRequest(
                currentUser.TenantId, companyId, request.ProductId, request.WarehouseId, request.Quantity, request.LotNumber,
                request.TransactionDate, request.ReferenceType, request.ReferenceId, request.Remark, currentUser.UserId, request.BatchNumber,
                request.SerialNumbers),
            cancellationToken);
    }
}
