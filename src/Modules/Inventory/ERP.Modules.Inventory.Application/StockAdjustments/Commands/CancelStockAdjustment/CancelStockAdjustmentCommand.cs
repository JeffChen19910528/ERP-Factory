using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Inventory.Application.StockAdjustments.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IStockAdjustmentRepository = global::ERP.Modules.Inventory.Domain.StockAdjustments.IStockAdjustmentRepository;

namespace ERP.Modules.Inventory.Application.StockAdjustments.Commands.CancelStockAdjustment;

public sealed record CancelStockAdjustmentCommand(Guid StockAdjustmentId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Inventory";
    public string EntityName => "StockAdjustment";
    public string Action => "Cancel";
    public string? EntityId => StockAdjustmentId.ToString();
}

public sealed class CancelStockAdjustmentCommandValidator : AbstractValidator<CancelStockAdjustmentCommand>
{
    public CancelStockAdjustmentCommandValidator() => RuleFor(x => x.StockAdjustmentId).NotEmpty();
}

public sealed class CancelStockAdjustmentCommandHandler(
    IStockAdjustmentRepository adjustmentRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CancelStockAdjustmentCommand>
{
    public async Task Handle(CancelStockAdjustmentCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var adjustment = await adjustmentRepository.GetByIdAsync(request.StockAdjustmentId, cancellationToken)
            ?? throw new EntityNotFoundException("StockAdjustment", request.StockAdjustmentId);

        adjustment.EnsureBelongsToCompany(companyId);
        adjustment.Cancel(currentUser.UserId);

        adjustmentRepository.Update(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
