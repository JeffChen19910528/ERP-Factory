using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.WarehouseManagement.Application.Picking.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBinRepository = global::ERP.Modules.WarehouseManagement.Domain.Bins.IBinRepository;
using IPickListRepository = global::ERP.Modules.WarehouseManagement.Domain.Picking.IPickListRepository;

namespace ERP.Modules.WarehouseManagement.Application.Picking.Commands.ConfirmPickListLine;

/// <summary>
/// Shared by an operator's manual UI action and by PickRfScanConfirmationHandler (Business Rule 9,
/// docs/specifications/usecases/warehouse/Picking.md) - no confirmation logic is duplicated between the
/// automated and manual paths. ScannedBinCode and ScannedProductId are each independently optional: a
/// manual submission typically supplies both at once; an RF Bin scan supplies only ScannedBinCode; an RF
/// Item scan supplies only ScannedProductId (plus Quantity/Lot/Batch/Serial) - Business Rule 9's own
/// "Bin scan vs Item scan" role inference maps directly onto these two independent slices of the same
/// command.
/// </summary>
public sealed record ConfirmPickListLineCommand(
    Guid PickListId, Guid PickListLineId, string? ScannedBinCode, Guid? ScannedProductId, decimal? Quantity, string? LotNumber,
    string? BatchNumber, string? SerialNumbers) : ICommand, IAuditableCommand
{
    public string ModuleName => "WarehouseManagement";
    public string EntityName => "PickList";
    public string Action => "ConfirmLine";
    public string? EntityId => PickListLineId.ToString();
}

public sealed class ConfirmPickListLineCommandValidator : AbstractValidator<ConfirmPickListLineCommand>
{
    public ConfirmPickListLineCommandValidator()
    {
        RuleFor(x => x.PickListId).NotEmpty();
        RuleFor(x => x.PickListLineId).NotEmpty();
        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.ScannedBinCode) || x.ScannedProductId.HasValue)
            .WithMessage("Either a Bin scan/entry or an Item scan/entry must be supplied.");
        RuleFor(x => x.Quantity).NotNull().GreaterThan(0).When(x => x.ScannedProductId.HasValue);
    }
}

public sealed class ConfirmPickListLineCommandHandler(
    IPickListRepository pickListRepository, IBinRepository binRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ConfirmPickListLineCommand>
{
    public async Task Handle(ConfirmPickListLineCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var pickList = await pickListRepository.GetByIdAsync(request.PickListId, cancellationToken)
            ?? throw new EntityNotFoundException("PickList", request.PickListId);

        pickList.EnsureBelongsToCompany(companyId);

        var line = pickList.Lines.FirstOrDefault(l => l.Id == request.PickListLineId)
            ?? throw new EntityNotFoundException("PickListLine", request.PickListLineId);

        Guid? confirmedBinId = null;
        var binMismatch = false;

        if (!string.IsNullOrWhiteSpace(request.ScannedBinCode))
        {
            var scannedBin = await binRepository.GetByCodeAsync(pickList.WarehouseId, request.ScannedBinCode, cancellationToken)
                ?? throw new DomainException("BIN_NOT_FOUND", $"No Bin with Code '{request.ScannedBinCode}' exists in this Warehouse.");

            confirmedBinId = scannedBin.Id;

            // Directed Picking must go exactly where directed; Manual, or a Line with no Suggested Bin,
            // accepts any confirmed Bin (Business Rule 5).
            binMismatch = line.IsDirected && line.SuggestedBinId.HasValue && scannedBin.Id != line.SuggestedBinId.Value;
        }

        pickList.ConfirmLine(
            line.Id, confirmedBinId, binMismatch, request.ScannedProductId, request.Quantity, request.LotNumber, request.BatchNumber,
            request.SerialNumbers, currentUser.UserId);

        pickListRepository.Update(pickList);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
