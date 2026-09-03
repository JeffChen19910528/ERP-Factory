using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICashReconciliationRepository = global::ERP.Modules.Finance.Domain.Cash.ICashReconciliationRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.ToggleCashReconciliationLine;

public sealed record ToggleCashReconciliationLineCommand(Guid CashReconciliationId, Guid CashTransactionId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashReconciliation";
    public string Action => "ToggleLine";
    public string? EntityId => CashReconciliationId.ToString();
}

public sealed class ToggleCashReconciliationLineCommandValidator : AbstractValidator<ToggleCashReconciliationLineCommand>
{
    public ToggleCashReconciliationLineCommandValidator()
    {
        RuleFor(x => x.CashReconciliationId).NotEmpty();
        RuleFor(x => x.CashTransactionId).NotEmpty();
    }
}

public sealed class ToggleCashReconciliationLineCommandHandler(
    ICashReconciliationRepository cashReconciliationRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ToggleCashReconciliationLineCommand>
{
    public async Task Handle(ToggleCashReconciliationLineCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var reconciliation = await cashReconciliationRepository.GetByIdAsync(request.CashReconciliationId, cancellationToken)
            ?? throw new EntityNotFoundException("CashReconciliation", request.CashReconciliationId);

        reconciliation.EnsureBelongsToCompany(companyId);
        reconciliation.ToggleLine(request.CashTransactionId, currentUser.UserId);

        cashReconciliationRepository.Update(reconciliation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
