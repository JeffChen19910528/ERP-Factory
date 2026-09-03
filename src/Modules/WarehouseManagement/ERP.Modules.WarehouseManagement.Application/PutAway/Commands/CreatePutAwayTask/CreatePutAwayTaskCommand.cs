using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Bins.Queries.SearchBins;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.Modules.WarehouseManagement.Domain.Bins;
using ERP.Modules.WarehouseManagement.Domain.PutAway;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPutAwayTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.PutAway.IPutAwayTaskRepository;
using IWarehouseTaskRepository = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.IWarehouseTaskRepository;
using PutAwayTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.PutAway.PutAwayTask;
using WarehouseTaskAggregate = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTask;
using WarehouseTaskPriority = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskPriority;
using WarehouseTaskType = global::ERP.Modules.WarehouseManagement.Domain.WarehouseTasks.WarehouseTaskType;

namespace ERP.Modules.WarehouseManagement.Application.PutAway.Commands.CreatePutAwayTask;

/// <summary>
/// Creates a PutAway-type WarehouseTask and its companion PutAwayTask together (Business Rule 1,
/// docs/specifications/usecases/warehouse/PutAway.md). Every Strategy always yields a concrete Suggested
/// Bin at Create time (Business Rule 2), so WarehouseTask's own "PutAway requires a Destination Bin"
/// invariant is never bypassed.
/// </summary>
public sealed record CreatePutAwayTaskCommand(
    Guid WarehouseId, Guid ProductId, decimal Quantity, string? LotNumber, string? BatchNumber, string? SerialNumbers,
    PutAwayStrategy Strategy, Guid? ExplicitBinId, string? ZoneCode, WarehouseTaskPriority Priority, string? SourceReferenceType,
    Guid? SourceReferenceId, string? Remark) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PutAwayTask";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreatePutAwayTaskCommandValidator : AbstractValidator<CreatePutAwayTaskCommand>
{
    public CreatePutAwayTaskCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.Quantity).GreaterThan(0);
        RuleFor(x => x.ExplicitBinId).NotEmpty().When(x => x.Strategy is PutAwayStrategy.FixedBin or PutAwayStrategy.Manual);
    }
}

public sealed class CreatePutAwayTaskCommandHandler(
    IPutAwayTaskRepository putAwayTaskRepository, IWarehouseTaskRepository warehouseTaskRepository, IBinRepository binRepository,
    IBinSearchReadStore binSearchReadStore, IWarehouseValidationService warehouseValidationService,
    IProductValidationService productValidationService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreatePutAwayTaskCommand, Guid>
{
    public async Task<Guid> Handle(CreatePutAwayTaskCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Put-away Task.");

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

        var suggestedBinId = await ResolveSuggestedBinAsync(request, companyId, cancellationToken);
        var isDirected = request.Strategy != PutAwayStrategy.Manual;

        var warehouseTask = WarehouseTaskAggregate.Create(
            currentUser.TenantId, companyId, WarehouseTaskType.PutAway, request.WarehouseId, request.ProductId, request.Quantity,
            request.LotNumber, request.BatchNumber, request.SerialNumbers, null, suggestedBinId, request.Priority,
            request.SourceReferenceType, request.SourceReferenceId, request.Remark, currentUser.UserId);

        warehouseTaskRepository.Add(warehouseTask);

        var putAwayTask = PutAwayTaskAggregate.Create(
            currentUser.TenantId, companyId, warehouseTask.Id, request.Strategy, suggestedBinId, isDirected, currentUser.UserId);

        putAwayTaskRepository.Add(putAwayTask);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return putAwayTask.Id;
    }

    private async Task<Guid> ResolveSuggestedBinAsync(CreatePutAwayTaskCommand request, Guid companyId, CancellationToken cancellationToken)
    {
        if (request.Strategy is PutAwayStrategy.FixedBin or PutAwayStrategy.Manual)
        {
            var explicitBinId = request.ExplicitBinId!.Value;
            var bin = await binRepository.GetByIdAsync(explicitBinId, cancellationToken)
                ?? throw new DomainException("BIN_NOT_FOUND", "The referenced Bin does not exist.");

            if (bin.WarehouseId != request.WarehouseId)
            {
                throw new BusinessRuleViolationException("PUT_AWAY_BIN_WAREHOUSE_MISMATCH", "The referenced Bin does not belong to this Task's Warehouse.");
            }

            return explicitBinId;
        }

        var candidatesPage = await binSearchReadStore.SearchAsync(
            new SearchBinsQuery(
                companyId, new ERP.BuildingBlocks.Application.Queries.PagedQueryParameters { PageSize = 200 }, request.WarehouseId,
                null, null, null, null, null, BinStatus.Active),
            cancellationToken);

        var candidates = candidatesPage.Items
            .Select(b => new BinCandidate(b.Id, b.Code, b.ZoneCode, Enum.Parse<BinStatus>(b.Status), Enum.Parse<BinType>(b.BinType)))
            .ToList();

        var suggestedBinId = BinSuggestionPolicy.Suggest(request.Strategy, candidates, request.ZoneCode, request.ExplicitBinId);

        return suggestedBinId
            ?? throw new BusinessRuleViolationException("PUT_AWAY_NO_BIN_AVAILABLE", "No suitable Bin is available for the selected strategy.");
    }
}
