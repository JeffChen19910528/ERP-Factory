using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using WarehouseAggregate = global::ERP.Modules.Warehouse.Domain.Warehouses.Warehouse;
using WarehouseRepository = global::ERP.Modules.Warehouse.Domain.Warehouses.IWarehouseRepository;
using WarehouseType = global::ERP.Modules.Warehouse.Domain.Warehouses.WarehouseType;

namespace ERP.Modules.Warehouse.Application.Warehouses.Commands.CreateWarehouse;

public sealed record CreateWarehouseCommand(string Code, string Name, WarehouseType Type) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Warehouse";
    public string EntityName => "Warehouse";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateWarehouseCommandValidator : AbstractValidator<CreateWarehouseCommand>
{
    public CreateWarehouseCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
    }
}

public sealed class CreateWarehouseCommandHandler(
    WarehouseRepository warehouseRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateWarehouseCommand, Guid>
{
    public async Task<Guid> Handle(CreateWarehouseCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Warehouse.");

        if (await warehouseRepository.CodeExistsAsync(companyId, request.Code, cancellationToken))
        {
            throw new DomainException("WAREHOUSE_CODE_TAKEN", $"Warehouse code '{request.Code}' already exists in this company.");
        }

        var warehouse = WarehouseAggregate.Create(currentUser.TenantId, companyId, request.Code, request.Name, request.Type, currentUser.UserId);

        warehouseRepository.Add(warehouse);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return warehouse.Id;
    }
}
