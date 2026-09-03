using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using WarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;

namespace ERP.Modules.Warehouse.Application.Warehouses.Commands.AddWarehouseZone;

public sealed record AddWarehouseZoneCommand(Guid WarehouseId, string Code, string Name) : ICommand, IAuditableCommand
{
    public string ModuleName => "Warehouse";
    public string EntityName => "Warehouse";
    public string Action => "AddZone";
    public string? EntityId => WarehouseId.ToString();
}

public sealed class AddWarehouseZoneCommandValidator : AbstractValidator<AddWarehouseZoneCommand>
{
    public AddWarehouseZoneCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class AddWarehouseZoneCommandHandler(
    WarehouseRepository warehouseRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddWarehouseZoneCommand>
{
    public async Task Handle(AddWarehouseZoneCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("Warehouse", request.WarehouseId);

        warehouse.AddZone(request.Code, request.Name, currentUser.UserId);
        warehouseRepository.Update(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
