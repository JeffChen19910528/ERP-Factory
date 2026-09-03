using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Accounts.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using AccountGroup = global::ERP.Modules.Finance.Domain.Accounts.AccountGroup;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;

namespace ERP.Modules.Finance.Application.Accounts.Commands.ReparentAccount;

public sealed record ReparentAccountCommand(Guid AccountId, Guid? NewParentAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "Account";
    public string Action => "Reparent";
    public string? EntityId => AccountId.ToString();
}

public sealed class ReparentAccountCommandValidator : AbstractValidator<ReparentAccountCommand>
{
    public ReparentAccountCommandValidator() => RuleFor(x => x.AccountId).NotEmpty();
}

public sealed class ReparentAccountCommandHandler(
    IAccountRepository accountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ReparentAccountCommand>
{
    public async Task Handle(ReparentAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var account = await accountRepository.GetByIdAsync(request.AccountId, cancellationToken)
            ?? throw new EntityNotFoundException("Account", request.AccountId);

        account.EnsureBelongsToCompany(companyId);

        AccountGroup? newParentAccountGroup = null;
        if (request.NewParentAccountId.HasValue)
        {
            var newParent = await accountRepository.GetByIdAsync(request.NewParentAccountId.Value, cancellationToken)
                ?? throw new EntityNotFoundException("Account", request.NewParentAccountId.Value);

            if (newParent.CompanyId != companyId)
            {
                throw new EntityNotFoundException("Account", request.NewParentAccountId.Value);
            }

            newParentAccountGroup = newParent.AccountGroup;
        }

        account.Reparent(request.NewParentAccountId, newParentAccountGroup, currentUser.UserId);

        accountRepository.Update(account);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
