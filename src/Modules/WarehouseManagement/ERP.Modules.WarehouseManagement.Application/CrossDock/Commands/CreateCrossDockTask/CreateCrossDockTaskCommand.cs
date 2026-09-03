using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CrossDockTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.CrossDockTask;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using ICrossDockTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.CrossDock.ICrossDockTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using WarehouseTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;
using WarehouseTaskType = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskType;

namespace ERP.Modules.WarehouseManagement.Application.CrossDock.Commands.CreateCrossDockTask;

/// <summary>
/// Creates a CrossDock-type WarehouseTask and its companion CrossDockTask together (Business Rule 1,
/// docs/specifications/usecases/warehouse/CrossDock.md). Manual Identification only this sprint (Business
/// Rule 3) - both SourceBinId and DestinationBinId are required, explicit caller input; no automatic
/// Goods-Receipt-to-Shipment-demand matching engine is built. BinType is validated at Create, not left to
/// convention (Business Rule 4) - the first Warehouse Management feature to inspect BinType as a business
/// rule rather than just existence/status.
/// </summary>
public sealed record CreateCrossDockTaskCommand(
    Guid WarehouseId, Guid ProductId, decimal Quantity, Guid SourceBinId, Guid DestinationBinId, string? LotNumber,
    string? BatchNumber, string? SerialNumbers, string? SourceReferenceType, Guid? SourceReferenceId, string? DemandReferenceType,
    Guid? DemandReferenceId, string? Remark) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "CrossDockTask";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCrossDockTaskCommandValidator : AbstractValidator<CreateCrossDockTaskCommand>
{
    public CreateCrossDockTaskCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.SourceBinId).NotEmpty();
        RuleFor(x => x.DestinationBinId).NotEmpty();
    }
}

public sealed class CreateCrossDockTaskCommandHandler(
    ICrossDockTaskRepository crossDockTaskRepository, IWarehouseTaskRepository warehouseTaskRepository, IBinRepository binRepository,
    IWarehouseValidationService warehouseValidationService, IProductValidationService productValidationService, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCrossDockTaskCommand, Guid>
{
    public async Task<Guid> Handle(CreateCrossDockTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Cross Dock Task.");

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        if (!warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "The referenced Warehouse must be Active.");
        }

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", "The referenced Product does not exist.");
        }

        if (!product.IsActive)
        {
            throw new BusinessRuleViolationException("PRODUCT_NOT_ACTIVE", "The referenced Product must be Active.");
        }

        var sourceBin = await binRepository.GetByIdAsync(request.SourceBinId, cancellationToken)
            ?? throw new DomainException("BIN_NOT_FOUND", "The referenced Source Bin does not exist.");

        if (sourceBin.WarehouseId != request.WarehouseId)
        {
            throw new BusinessRuleViolationException("CROSS_DOCK_SOURCE_BIN_WAREHOUSE_MISMATCH", "The Source Bin does not belong to this Task's Warehouse.");
        }

        if (sourceBin.Status != BinStatus.Active)
        {
            throw new BusinessRuleViolationException("CROSS_DOCK_SOURCE_BIN_NOT_ACTIVE", "The Source Bin must be Active.");
        }

        if (sourceBin.BinType != BinType.Receiving)
        {
            throw new BusinessRuleViolationException("CROSS_DOCK_SOURCE_MUST_BE_RECEIVING", "The Source Bin must be of BinType Receiving.");
        }

        var destinationBin = await binRepository.GetByIdAsync(request.DestinationBinId, cancellationToken)
            ?? throw new DomainException("BIN_NOT_FOUND", "The referenced Destination Bin does not exist.");

        if (destinationBin.WarehouseId != request.WarehouseId)
        {
            throw new BusinessRuleViolationException("CROSS_DOCK_DESTINATION_BIN_WAREHOUSE_MISMATCH", "The Destination Bin does not belong to this Task's Warehouse.");
        }

        if (destinationBin.Status != BinStatus.Active)
        {
            throw new BusinessRuleViolationException("CROSS_DOCK_DESTINATION_BIN_NOT_ACTIVE", "The Destination Bin must be Active.");
        }

        if (destinationBin.BinType is not (BinType.Staging or BinType.Shipping))
        {
            throw new BusinessRuleViolationException(
                "CROSS_DOCK_DESTINATION_MUST_BE_STAGING_OR_SHIPPING", "The Destination Bin must be of BinType Staging or Shipping.");
        }

        var warehouseTask = WarehouseTaskAggregate.Create(
            currentUser.TenantId, companyId, WarehouseTaskType.CrossDock, request.WarehouseId, request.ProductId, request.Quantity,
            request.LotNumber, request.BatchNumber, request.SerialNumbers, request.SourceBinId, request.DestinationBinId,
            WarehouseTaskPriority.Medium, request.SourceReferenceType, request.SourceReferenceId, request.Remark, currentUser.UserId);

        warehouseTaskRepository.Add(warehouseTask);

        var crossDockTask = CrossDockTaskAggregate.Create(
            currentUser.TenantId, companyId, warehouseTask.Id, request.SourceBinId, request.DestinationBinId,
            request.SourceReferenceType, request.SourceReferenceId, request.DemandReferenceType, request.DemandReferenceId,
            request.Remark, currentUser.UserId);

        crossDockTaskRepository.Add(crossDockTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return crossDockTask.Id;
    }
}
