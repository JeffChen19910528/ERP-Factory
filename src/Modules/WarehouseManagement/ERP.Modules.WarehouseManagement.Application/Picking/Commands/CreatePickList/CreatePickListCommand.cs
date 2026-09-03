using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using PickingStrategy = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickingStrategy;
using PickListAggregate = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickList;
using PickListLineInput = global::ERP.Modules.WarehouseManagement.Domain.Picking.PickListLineInput;
using WarehouseTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;
using WarehouseTaskType = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskType;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Commands.CreatePickList;

/// <summary>
/// Loads the referenced Shipment's own Lines via IShipmentReadService (Business Rule 2, docs/specifications/
/// usecases/warehouse/Picking.md) - Lines are always derived, never hand-typed. Creates one linked
/// WarehouseTask (TaskType = Picking) per derived Line before constructing the PickList aggregate itself
/// (mirrors CreatePutAwayTaskCommandHandler's own "WarehouseTask first, companion aggregate second" order).
/// Directed strategy resolves each Line's SuggestedBinId via the existing BinSuggestionPolicy (Business Rule
/// 3); Manual leaves it null. WarehouseTask's own "Picking requires a Source Bin" invariant is unconditional
/// and reused unchanged (precondition), so even under Manual strategy the linked WarehouseTask itself still
/// needs a concrete Bin - resolved the same way Directed resolves its own suggestion (first Active Picking/
/// Storage Bin), but never surfaced as PickListLine.SuggestedBinId, which Business Rule 3 requires to stay
/// null for Manual. This reconciles the two rules without changing WarehouseTask.
/// </summary>
public sealed record CreatePickListCommand(Guid ShipmentId, PickingStrategy Strategy, string? ZoneCode, string? Remark)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PickList";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreatePickListCommandValidator : AbstractValidator<CreatePickListCommand>
{
    public CreatePickListCommandValidator() => RuleFor(x => x.ShipmentId).NotEmpty();
}

public sealed class CreatePickListCommandHandler(
    IPickListRepository pickListRepository, IWarehouseTaskRepository warehouseTaskRepository, IBinSearchReadStore binSearchReadStore,
    IShipmentReadService shipmentReadService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreatePickListCommand, Guid>
{
    public async Task<Guid> Handle(CreatePickListCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Pick List.");

        var shipment = await shipmentReadService.GetShipmentAsync(request.ShipmentId, cancellationToken)
            ?? throw new DomainException("PICK_LIST_SHIPMENT_NOT_FOUND", "The referenced Shipment does not exist.");

        if (!string.Equals(shipment.Status, "Picking", StringComparison.OrdinalIgnoreCase))
        {
            throw new BusinessRuleViolationException("PICK_LIST_SHIPMENT_NOT_PICKING", "The referenced Shipment must be in Picking status.");
        }

        if (shipment.Lines.Count == 0)
        {
            throw new BusinessRuleViolationException("PICK_LIST_SHIPMENT_HAS_NO_LINES", "The referenced Shipment has no Lines to pick.");
        }

        var existing = await pickListRepository.GetByShipmentIdAsync(request.ShipmentId, cancellationToken);
        if (existing is not null)
        {
            throw new BusinessRuleViolationException("PICK_LIST_ALREADY_EXISTS_FOR_SHIPMENT", "A Pick List already exists for this Shipment.");
        }

        var candidatesPage = await binSearchReadStore.SearchAsync(
            new SearchBinsQuery(
                companyId, new PagedQueryParameters { PageSize = 200 }, shipment.WarehouseId, null, null, null, null, null,
                BinStatus.Active),
            cancellationToken);

        var candidates = candidatesPage.Items
            .Select(b => new BinCandidate(b.Id, b.Code, b.ZoneCode, Enum.Parse<BinStatus>(b.Status), Enum.Parse<BinType>(b.BinType)))
            .ToList();

        var isDirected = request.Strategy == PickingStrategy.Directed;

        Guid? directedBinId = isDirected
            ? BinSuggestionPolicy.Suggest(
                string.IsNullOrWhiteSpace(request.ZoneCode) ? PutAwayStrategy.NearestEmptyBin : PutAwayStrategy.ZoneBased,
                candidates, request.ZoneCode, null)
            : null;

        if (isDirected && directedBinId is null)
        {
            throw new BusinessRuleViolationException("PICK_LIST_NO_BIN_AVAILABLE", "No suitable Bin is available for Directed Picking.");
        }

        // The linked WarehouseTask always needs a concrete Source Bin, regardless of PickingStrategy (see
        // this handler's own doc comment).
        var warehouseTaskSourceBinId = directedBinId ?? BinSuggestionPolicy.Suggest(PutAwayStrategy.NearestEmptyBin, candidates, null, null)
            ?? throw new BusinessRuleViolationException("PICK_LIST_NO_BIN_AVAILABLE", "No suitable Bin is available to open Picking Tasks against.");

        var lineInputs = new List<PickListLineInput>();

        foreach (var shipmentLine in shipment.Lines)
        {
            var warehouseTask = WarehouseTaskAggregate.Create(
                currentUser.TenantId, companyId, WarehouseTaskType.Picking, shipment.WarehouseId, shipmentLine.ProductId,
                shipmentLine.Quantity, null, null, null, warehouseTaskSourceBinId, null, WarehouseTaskPriority.Medium,
                "Sales.Shipment", request.ShipmentId, null, currentUser.UserId);

            warehouseTaskRepository.Add(warehouseTask);

            lineInputs.Add(new PickListLineInput(shipmentLine.Id, shipmentLine.ProductId, shipmentLine.Quantity, directedBinId, isDirected, warehouseTask.Id));
        }

        var pickList = PickListAggregate.Create(
            currentUser.TenantId, companyId, request.ShipmentId, shipment.WarehouseId, request.Strategy, request.Remark, lineInputs,
            currentUser.UserId);

        pickListRepository.Add(pickList);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return pickList.Id;
    }
}
