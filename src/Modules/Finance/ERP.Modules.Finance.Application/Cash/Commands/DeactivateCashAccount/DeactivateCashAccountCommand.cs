using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.DeactivateCashAccount;

public sealed record DeactivateCashAccountCommand(Guid CashAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashAccount";
    public string Action => "Deactivate";
    public string? EntityId => CashAccountId.ToString();
}

public sealed class DeactivateCashAccountCommandValidator : AbstractValidator<DeactivateCashAccountCommand>
{
    public DeactivateCashAccountCommandValidator() => RuleFor(x => x.CashAccountId).NotEmpty();
}

public sealed class DeactivateCashAccountCommandHandler(ICashAccountRepository cashAccountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<DeactivateCashAccountCommand>
{
    public async Task Handle(DeactivateCashAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var cashAccount = await cashAccountRepository.GetByIdAsync(request.CashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.CashAccountId);

        cashAccount.EnsureBelongsToCompany(companyId);
        cashAccount.Deactivate(currentUser.UserId);

        cashAccountRepository.Update(cashAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
