using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Accounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Accounts.Commands.ActivateAccount;

public sealed record ActivateAccountCommand(Guid AccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Account";
    public string Action => "Activate";
    public string? EntityId => AccountId.ToString();
}

public sealed class ActivateAccountCommandValidator : AbstractValidator<ActivateAccountCommand>
{
    public ActivateAccountCommandValidator() => RuleFor(x => x.AccountId).NotEmpty();
}

public sealed class ActivateAccountCommandHandler(
    IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ActivateAccountCommand>
{
    public async Task Handle(ActivateAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", request.AccountId);

        account.EnsureBelongsToCompany(companyId);
        account.Activate(currentUser.UserId);

        accountRepository.Update(account);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
