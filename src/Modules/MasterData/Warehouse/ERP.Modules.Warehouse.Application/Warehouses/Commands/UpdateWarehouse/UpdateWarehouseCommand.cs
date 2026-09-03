using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using WarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;

namespace ERP.Modules.Warehouse.Application.Warehouses.Commands.UpdateWarehouse;

public sealed record UpdateWarehouseCommand(Guid WarehouseId, string Name, string? Line1, string? City, string? PostalCode, string? CountryCode)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Warehouse";
    public string EntityName => "Warehouse";
    public string Action => "Update";
    public string? EntityId => WarehouseId.ToString();
}

public sealed class UpdateWarehouseCommandValidator : AbstractValidator<UpdateWarehouseCommand>
{
    public UpdateWarehouseCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateWarehouseCommandHandler(
    WarehouseRepository warehouseRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateWarehouseCommand>
{
    public async Task Handle(UpdateWarehouseCommand request, CancellationToken cancellationToken)
    {
        var warehouse = await warehouseRepository.GetByIdAsync(request.WarehouseId, cancellationToken)
            ?? throw new EntityNotFoundException("Warehouse", request.WarehouseId);

        warehouse.Update(request.Name, request.Line1, request.City, request.PostalCode, request.CountryCode, currentUser.UserId);
        warehouseRepository.Update(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
