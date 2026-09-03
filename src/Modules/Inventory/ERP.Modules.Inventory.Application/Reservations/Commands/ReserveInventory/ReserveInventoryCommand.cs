using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.Modules.Inventory.Application.Reservations.Dtos;
using ERP.Modules.Inventory.Application.Reservations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using InventoryReservationAggregate = global::ERP.Modules.Inventory.Domain.Reservations.InventoryReservation;
using IInventoryReservationRepository = global::ERP.Modules.Inventory.Domain.Reservations.IInventoryReservationRepository;

namespace ERP.Modules.Inventory.Application.Reservations.Commands.ReserveInventory;

/// <summary>
/// Direct/manual reservation entry point (`POST /api/v1/inventory/reservations`) - "Only approved
/// Sales Orders can reserve inventory" is enforced by the *caller* (Sales only ever triggers this via
/// the event-driven path after SalesOrder.Approve()); this command itself is source-agnostic so any
/// future module can request a reservation the same way, and so this can be exercised/tested directly.
/// </summary>
public sealed record ReserveInventoryCommand(
    string SourceModule, string SourceEntityId, Guid WarehouseId, int Priority, DateTimeOffset? ExpiresAt,
    IReadOnlyCollection<ReservationLineInput> Lines) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "InventoryReservation";
    public string Action => "Reserve";
    public string? EntityId => null;
}

public sealed class ReserveInventoryCommandValidator : AbstractValidator<ReserveInventoryCommand>
{
    public ReserveInventoryCommandValidator()
    {
        RuleFor(x => x.SourceModule).NotEmpty();
        RuleFor(x => x.SourceEntityId).NotEmpty();
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Lines).NotEmpty();
        RuleForEach(x => x.Lines).ChildRules(line => line.RuleFor(l => l.Quantity).GreaterThan(0));
    }
}

public sealed class ReserveInventoryCommandHandler(
    IInventoryReservationRepository reservationRepository,
    IProductValidationService productValidationService,
    IWarehouseValidationService warehouseValidationService,
    IReservationAllocationService allocationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ReserveInventoryCommand, Guid>
{
    public async Task<Guid> Handle(ReserveInventoryCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to reserve inventory.");

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        if (!warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "Warehouse must be Active.");
        }

        foreach (var line in request.Lines)
        {
            var product = await productValidationService.GetAsync(line.ProductId, cancellationToken);
            if (!product.Exists)
            {
                throw new DomainException("PRODUCT_NOT_FOUND", $"Product '{line.ProductId}' does not exist.");
            }

            if (!product.IsActive)
            {
                throw new BusinessRuleViolationException("PRODUCT_NOT_ACTIVE", $"Product '{line.ProductId}' must be Active.");
            }
        }

        var reservation = InventoryReservationAggregate.Create(
            currentUser.TenantId, companyId, request.SourceModule, request.SourceEntityId, request.WarehouseId,
            request.Priority, request.ExpiresAt, request.Lines.Select(l => (l.ProductId, l.Quantity, l.WarehouseId)).ToArray(),
            currentUser.UserId);

        await allocationService.AllocateAsync(reservation, currentUser.UserId, cancellationToken);

        reservationRepository.Add(reservation);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return reservation.Id;
    }
}
