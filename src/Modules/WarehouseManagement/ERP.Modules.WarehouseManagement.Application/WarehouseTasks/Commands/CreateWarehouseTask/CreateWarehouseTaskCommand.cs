using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using WarehouseTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;
using WarehouseTaskType = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskType;

namespace ERP.Modules.WarehouseManagement.Application.WarehouseTasks.Commands.CreateWarehouseTask;

public sealed record CreateWarehouseTaskCommand(
    WarehouseTaskType TaskType, Guid WarehouseId, Guid ProductId, decimal Quantity, string? LotNumber,
    string? BatchNumber, string? SerialNumbers, Guid? SourceBinId, Guid? DestinationBinId,
    WarehouseTaskPriority Priority, string? SourceReferenceType, Guid? SourceReferenceId, string? Remark)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "WarehouseTask";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateWarehouseTaskCommandValidator : AbstractValidator<CreateWarehouseTaskCommand>
{
    public CreateWarehouseTaskCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
    }
}

public sealed class CreateWarehouseTaskCommandHandler(
    IWarehouseTaskRepository taskRepository,
    IBinRepository binRepository,
    IWarehouseValidationService warehouseValidationService,
    IProductValidationService productValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateWarehouseTaskCommand, Guid>
{
    public async Task<Guid> Handle(CreateWarehouseTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Warehouse Task.");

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

        await EnsureBinBelongsToWarehouseAsync(request.SourceBinId, request.WarehouseId, cancellationToken);
        await EnsureBinBelongsToWarehouseAsync(request.DestinationBinId, request.WarehouseId, cancellationToken);

        var task = WarehouseTaskAggregate.Create(
            currentUser.TenantId, companyId, request.TaskType, request.WarehouseId, request.ProductId, request.Quantity,
            request.LotNumber, request.BatchNumber, request.SerialNumbers, request.SourceBinId, request.DestinationBinId,
            request.Priority, request.SourceReferenceType, request.SourceReferenceId, request.Remark, currentUser.UserId);

        taskRepository.Add(task);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return task.Id;
    }

    private async Task EnsureBinBelongsToWarehouseAsync(Guid? binId, Guid warehouseId, CancellationToken cancellationToken)
    {
        if (!binId.HasValue)
        {
            return;
        }

        var bin = await binRepository.GetByIdAsync(binId.Value, cancellationToken)
            ?? throw new DomainException("BIN_NOT_FOUND", $"Bin '{binId}' does not exist.");

        if (bin.WarehouseId != warehouseId)
        {
            throw new BusinessRuleViolationException(
                "WAREHOUSE_TASK_BIN_WAREHOUSE_MISMATCH", "The referenced Bin does not belong to this Task's Warehouse.");
        }
    }
}
