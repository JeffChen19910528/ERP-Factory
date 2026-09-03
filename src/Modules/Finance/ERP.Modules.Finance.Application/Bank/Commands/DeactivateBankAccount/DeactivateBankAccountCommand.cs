using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.DeactivateBankAccount;

public sealed record DeactivateBankAccountCommand(Guid BankAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankAccount";
    public string Action => "Deactivate";
    public string? EntityId => BankAccountId.ToString();
}

public sealed class DeactivateBankAccountCommandValidator : AbstractValidator<DeactivateBankAccountCommand>
{
    public DeactivateBankAccountCommandValidator() => RuleFor(x => x.BankAccountId).NotEmpty();
}

public sealed class DeactivateBankAccountCommandHandler(IBankAccountRepository bankAccountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<DeactivateBankAccountCommand>
{
    public async Task Handle(DeactivateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.BankAccountId);

        bankAccount.EnsureBelongsToCompany(companyId);
        bankAccount.Deactivate(currentUser.UserId);

        bankAccountRepository.Update(bankAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
