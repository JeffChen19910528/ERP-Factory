using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.UpdateCashAccount;

public sealed record UpdateCashAccountCommand(Guid CashAccountId, string AccountName, string? Custodian) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashAccount";
    public string Action => "Update";
    public string? EntityId => CashAccountId.ToString();
}

public sealed class UpdateCashAccountCommandValidator : AbstractValidator<UpdateCashAccountCommand>
{
    public UpdateCashAccountCommandValidator()
    {
        RuleFor(x => x.CashAccountId).NotEmpty();
        RuleFor(x => x.AccountName).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateCashAccountCommandHandler(ICashAccountRepository cashAccountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<UpdateCashAccountCommand>
{
    public async Task Handle(UpdateCashAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var cashAccount = await cashAccountRepository.GetByIdAsync(request.CashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.CashAccountId);

        cashAccount.EnsureBelongsToCompany(companyId);
        cashAccount.Update(request.AccountName, request.Custodian, currentUser.UserId);

        cashAccountRepository.Update(cashAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
