using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Bank.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IBankAccountRepository = global::ERP.Modules.Finance.Domain.Bank.IBankAccountRepository;

namespace ERP.Modules.Finance.Application.Bank.Commands.UpdateBankAccount;

public sealed record UpdateBankAccountCommand(Guid BankAccountId, string AccountName, string BankName, string? BranchName, string? SwiftCode)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "BankAccount";
    public string Action => "Update";
    public string? EntityId => BankAccountId.ToString();
}

public sealed class UpdateBankAccountCommandValidator : AbstractValidator<UpdateBankAccountCommand>
{
    public UpdateBankAccountCommandValidator()
    {
        RuleFor(x => x.BankAccountId).NotEmpty();
        RuleFor(x => x.AccountName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.BankName).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateBankAccountCommandHandler(IBankAccountRepository bankAccountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<UpdateBankAccountCommand>
{
    public async Task Handle(UpdateBankAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var bankAccount = await bankAccountRepository.GetByIdAsync(request.BankAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("BankAccount", request.BankAccountId);

        bankAccount.EnsureBelongsToCompany(companyId);
        bankAccount.Update(request.AccountName, request.BankName, request.BranchName, request.SwiftCode, currentUser.UserId);

        bankAccountRepository.Update(bankAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
