using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.ActivateBankAccount;

public sealed record ActivateBankAccountCommand(Guid BankAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankAccount";
    public string Action => "Activate";
    public string? EntityId => BankAccountId.ToString();
}

public sealed class ActivateBankAccountCommandValidator : AbstractValidator<ActivateBankAccountCommand>
{
    public ActivateBankAccountCommandValidator() => RuleFor(x => x.BankAccountId).NotEmpty();
}

public sealed class ActivateBankAccountCommandHandler(IBankAccountRepository bankAccountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ActivateBankAccountCommand>
{
    public async Task Handle(ActivateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.BankAccountId);

        bankAccount.EnsureBelongsToCompany(companyId);
        bankAccount.Activate(currentUser.UserId);

        bankAccountRepository.Update(bankAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
