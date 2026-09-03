using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Cash.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ICashAccountRepository = global::ERP.Modules.Finance.Domain.Cash.ICashAccountRepository;

namespace ERP.Modules.Finance.Application.Cash.Commands.CloseCashAccount;

public sealed record CloseCashAccountCommand(Guid CashAccountId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "CashAccount";
    public string Action => "Close";
    public string? EntityId => CashAccountId.ToString();
}

public sealed class CloseCashAccountCommandValidator : AbstractValidator<CloseCashAccountCommand>
{
    public CloseCashAccountCommandValidator() => RuleFor(x => x.CashAccountId).NotEmpty();
}

public sealed class CloseCashAccountCommandHandler(ICashAccountRepository cashAccountRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CloseCashAccountCommand>
{
    public async Task Handle(CloseCashAccountCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var cashAccount = await cashAccountRepository.GetByIdAsync(request.CashAccountId, cancellationToken)
            ?? throw new EntityNotFoundException("CashAccount", request.CashAccountId);

        cashAccount.EnsureBelongsToCompany(companyId);
        cashAccount.Close(currentUser.UserId);

        cashAccountRepository.Update(cashAccount);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
