using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Accounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Accounts.Commands.DeactivateAccount;

public sealed record DeactivateAccountCommand(Guid AccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Account";
    public string Action => "Deactivate";
    public string? EntityId => AccountId.ToString();
}

public sealed class DeactivateAccountCommandValidator : AbstractValidator<DeactivateAccountCommand>
{
    public DeactivateAccountCommandValidator() => RuleFor(x => x.AccountId).NotEmpty();
}

public sealed class DeactivateAccountCommandHandler(
    IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<DeactivateAccountCommand>
{
    public async Task Handle(DeactivateAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", request.AccountId);

        account.EnsureBelongsToCompany(companyId);
        account.Deactivate(currentUser.UserId);

        accountRepository.Update(account);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
