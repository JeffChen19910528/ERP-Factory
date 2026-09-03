using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using WarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;

namespace ERP.Modules.Warehouse.Application.Warehouses.Commands.ArchiveWarehouse;

public sealed record ArchiveWarehouseCommand(Guid WarehouseId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Warehouse";
    public string EntityName => "Warehouse";
    public string Action => "Archive";
    public string? EntityId => WarehouseId.ToString();
}

public sealed class ArchiveWarehouseCommandValidator : AbstractValidator<ArchiveWarehouseCommand>
{
    public ArchiveWarehouseCommandValidator() => RuleFor(x => x.WarehouseId).NotEmpty();
}

public sealed class ArchiveWarehouseCommandHandler(
    WarehouseRepository warehouseRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveWarehouseCommand>
{
    public async Task Handle(ArchiveWarehouseCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("Warehouse", request.WarehouseId);

        warehouse.Archive(currentUser.UserId);
        warehouseRepository.Update(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
