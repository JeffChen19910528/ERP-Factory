using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Accounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Accounts.Commands.CloseAccount;

public sealed record CloseAccountCommand(Guid AccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Account";
    public string Action => "Close";
    public string? EntityId => AccountId.ToString();
}

public sealed class CloseAccountCommandValidator : AbstractValidator<CloseAccountCommand>
{
    public CloseAccountCommandValidator() => RuleFor(x => x.AccountId).NotEmpty();
}

public sealed class CloseAccountCommandHandler(
    IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<CloseAccountCommand>
{
    public async Task Handle(CloseAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", request.AccountId);

        account.EnsureBelongsToCompany(companyId);
        account.Close(currentUser.UserId);

        accountRepository.Update(account);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
