using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.ActivateCashAccount;

public sealed record ActivateCashAccountCommand(Guid CashAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashAccount";
    public string Action => "Activate";
    public string? EntityId => CashAccountId.ToString();
}

public sealed class ActivateCashAccountCommandValidator : AbstractValidator<ActivateCashAccountCommand>
{
    public ActivateCashAccountCommandValidator() => RuleFor(x => x.CashAccountId).NotEmpty();
}

public sealed class ActivateCashAccountCommandHandler(ICashAccountRepository cashAccountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ActivateCashAccountCommand>
{
    public async Task Handle(ActivateCashAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var cashAccount = await cashAccountRepository.GetByIdAsync(request.CashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.CashAccountId);

        cashAccount.EnsureBelongsToCompany(companyId);
        cashAccount.Activate(currentUser.UserId);

        cashAccountRepository.Update(cashAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
