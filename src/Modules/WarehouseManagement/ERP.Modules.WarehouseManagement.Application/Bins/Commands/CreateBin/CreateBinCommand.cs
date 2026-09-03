using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using BinAggregate = global::ERP.Modules.WarehouseManagement.Domain.Bins.Bin;
using BinType = global::ERP.Modules.WarehouseManagement.Domain.Bins.BinType;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;

namespace ERP.Modules.WarehouseManagement.Application.Bins.Commands.CreateBin;

public sealed record CreateBinCommand(
    Guid WarehouseId, string Code, string ZoneCode, string AisleCode, string RackCode, string ShelfCode,
    BinType BinType, decimal? CapacityMaxQuantity, string? CapacityUnitOfMeasure, string? Remark)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "Bin";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateBinCommandValidator : AbstractValidator<CreateBinCommand>
{
    public CreateBinCommandValidator()
    {
        RuleFor(x => x.WarehouseId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty();
        RuleFor(x => x.ZoneCode).NotEmpty();
        RuleFor(x => x.AisleCode).NotEmpty();
        RuleFor(x => x.RackCode).NotEmpty();
        RuleFor(x => x.ShelfCode).NotEmpty();
        RuleFor(x => x.CapacityMaxQuantity).GreaterThan(0).When(x => x.CapacityMaxQuantity.HasValue);
    }
}

public sealed class CreateBinCommandHandler(
    IBinRepository binRepository,
    IWarehouseValidationService warehouseValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateBinCommand, Guid>
{
    public async Task<Guid> Handle(CreateBinCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Bin.");

        var warehouse = await warehouseValidationService.GetAsync(request.WarehouseId, cancellationToken);
        if (!warehouse.Exists)
        {
            throw new DomainException("WAREHOUSE_NOT_FOUND", "The referenced Warehouse does not exist.");
        }

        if (!warehouse.IsActive)
        {
            throw new BusinessRuleViolationException("WAREHOUSE_NOT_ACTIVE", "The referenced Warehouse must be Active.");
        }

        if (await binRepository.ExistsWithCodeInWarehouseAsync(request.WarehouseId, request.Code, cancellationToken: cancellationToken))
        {
            throw new BusinessRuleViolationException("BIN_CODE_DUPLICATE_IN_WAREHOUSE", $"Bin Code '{request.Code}' already exists in this Warehouse.");
        }

        var bin = BinAggregate.Create(
            currentUser.TenantId, companyId, request.WarehouseId, request.Code, request.ZoneCode, request.AisleCode,
            request.RackCode, request.ShelfCode, request.BinType, request.CapacityMaxQuantity, request.CapacityUnitOfMeasure,
            request.Remark, currentUser.UserId);

        binRepository.Add(bin);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return bin.Id;
    }
}
