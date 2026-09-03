using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.CloseBankAccount;

public sealed record CloseBankAccountCommand(Guid BankAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankAccount";
    public string Action => "Close";
    public string? EntityId => BankAccountId.ToString();
}

public sealed class CloseBankAccountCommandValidator : AbstractValidator<CloseBankAccountCommand>
{
    public CloseBankAccountCommandValidator() => RuleFor(x => x.BankAccountId).NotEmpty();
}

public sealed class CloseBankAccountCommandHandler(IBankAccountRepository bankAccountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CloseBankAccountCommand>
{
    public async Task Handle(CloseBankAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.BankAccountId);

        bankAccount.EnsureBelongsToCompany(companyId);
        bankAccount.Close(currentUser.UserId);

        bankAccountRepository.Update(bankAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
