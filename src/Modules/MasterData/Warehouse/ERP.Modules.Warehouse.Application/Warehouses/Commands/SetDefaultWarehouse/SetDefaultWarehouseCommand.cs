using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using WarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;

namespace ERP.Modules.Warehouse.Application.Warehouses.Commands.SetDefaultWarehouse;

public sealed record SetDefaultWarehouseCommand(Guid WarehouseId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Warehouse";
    public string EntityName => "Warehouse";
    public string Action => "SetDefault";
    public string? EntityId => WarehouseId.ToString();
}

public sealed class SetDefaultWarehouseCommandValidator : AbstractValidator<SetDefaultWarehouseCommand>
{
    public SetDefaultWarehouseCommandValidator() => RuleFor(x => x.WarehouseId).NotEmpty();
}

/// <summary>Only one default Warehouse per Company - clears the previous default (same aggregate type, single transaction) before setting the new one.</summary>
public sealed class SetDefaultWarehouseCommandHandler(
    WarehouseRepository warehouseRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SetDefaultWarehouseCommand>
{
    public async Task Handle(SetDefaultWarehouseCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("Warehouse", request.WarehouseId);

        var currentDefault = await warehouseRepository.GetDefaultAsync(warehouse.CompanyId, cancellationToken);
        if (currentDefault is not null && currentDefault.Id != warehouse.Id)
        {
            currentDefault.ClearDefault(currentUser.UserId);
            warehouseRepository.Update(currentDefault);
        }

        warehouse.MarkAsDefault(currentUser.UserId);
        warehouseRepository.Update(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
