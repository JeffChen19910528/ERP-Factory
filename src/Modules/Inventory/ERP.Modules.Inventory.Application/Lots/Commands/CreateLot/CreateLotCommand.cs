using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.Common.Ports;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using LotAggregate = global::ERP.Modules.Inventory.Domain.Lots.Lot;
using ILotRepository = global::ERP.Modules.Inventory.Domain.Lots.ILotRepository;

namespace ERP.Modules.Inventory.Application.Lots.Commands.CreateLot;

public sealed record CreateLotCommand(
    Guid ProductId, string LotNumber, DateOnly? ManufacturingDate, DateOnly? ExpirationDate, string? SupplierLotNumber,
    string? Remark) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "Lot";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateLotCommandValidator : AbstractValidator<CreateLotCommand>
{
    public CreateLotCommandValidator()
    {
        RuleFor(x => x.ProductId).NotEmpty();
        RuleFor(x => x.LotNumber).NotEmpty();
    }
}

/// <summary>Lot Creation never touches StockItem/InventoryTransaction - see
/// docs/specifications/usecases/inventory/LotManagement.md's "Lot lifecycle is independent from Inventory
/// Transactions" rule. A Lot can be registered before or after a Goods Receipt first posts a StockItem row
/// under the same LotNumber; neither order is required by this handler.</summary>
public sealed class CreateLotCommandHandler(
    ILotRepository lotRepository,
    IProductValidationService productValidationService,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateLotCommand, Guid>
{
    public async Task<Guid> Handle(CreateLotCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Lot.");

        var product = await productValidationService.GetAsync(request.ProductId, cancellationToken);
        if (!product.Exists)
        {
            throw new DomainException("PRODUCT_NOT_FOUND", "The referenced Product does not exist.");
        }

        var existing = await lotRepository.GetByLotNumberAsync(companyId, request.ProductId, request.LotNumber, cancellationToken);
        if (existing is not null)
        {
            throw new BusinessRuleViolationException("LOT_ALREADY_EXISTS", $"Lot '{request.LotNumber}' already exists for this Product.");
        }

        var lot = LotAggregate.Create(
            currentUser.TenantId, companyId, request.ProductId, request.LotNumber, request.ManufacturingDate,
            request.ExpirationDate, request.SupplierLotNumber, request.Remark, currentUser.UserId);

        lotRepository.Add(lot);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return lot.Id;
    }
}
