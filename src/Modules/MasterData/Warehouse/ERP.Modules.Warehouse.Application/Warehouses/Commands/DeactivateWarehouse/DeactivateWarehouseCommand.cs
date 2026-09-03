using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using WarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;

namespace ERP.Modules.Warehouse.Application.Warehouses.Commands.DeactivateWarehouse;

public sealed record DeactivateWarehouseCommand(Guid WarehouseId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Warehouse";
    public string EntityName => "Warehouse";
    public string Action => "Deactivate";
    public string? EntityId => WarehouseId.ToString();
}

public sealed class DeactivateWarehouseCommandValidator : AbstractValidator<DeactivateWarehouseCommand>
{
    public DeactivateWarehouseCommandValidator() => RuleFor(x => x.WarehouseId).NotEmpty();
}

public sealed class DeactivateWarehouseCommandHandler(
    WarehouseRepository warehouseRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateWarehouseCommand>
{
    public async Task Handle(DeactivateWarehouseCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("Warehouse", request.WarehouseId);

        warehouse.Deactivate(currentUser.UserId);
        warehouseRepository.Update(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
