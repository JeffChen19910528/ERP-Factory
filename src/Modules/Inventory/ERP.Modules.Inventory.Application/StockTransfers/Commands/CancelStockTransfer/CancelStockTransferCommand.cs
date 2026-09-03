using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.StockTransfers.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IStockTransferRepository = global::ERP.Modules.Inventory.Domain.StockTransfers.IStockTransferRepository;

namespace ERP.Modules.Inventory.Application.StockTransfers.Commands.CancelStockTransfer;

public sealed record CancelStockTransferCommand(Guid StockTransferId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockTransfer";
    public string Action => "Cancel";
    public string? EntityId => StockTransferId.ToString();
}

public sealed class CancelStockTransferCommandValidator : AbstractValidator<CancelStockTransferCommand>
{
    public CancelStockTransferCommandValidator() => RuleFor(x => x.StockTransferId).NotEmpty();
}

public sealed class CancelStockTransferCommandHandler(
    IStockTransferRepository transferRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelStockTransferCommand>
{
    public async Task Handle(CancelStockTransferCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var transfer = await transferRepository.GetByIdAsync(request.StockTransferId, cancellationToken)
            ?? throw new EntityNotFoundException("StockTransfer", request.StockTransferId);

        transfer.EnsureBelongsToCompany(companyId);
        transfer.Cancel(currentUser.UserId);

        transferRepository.Update(transfer);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
