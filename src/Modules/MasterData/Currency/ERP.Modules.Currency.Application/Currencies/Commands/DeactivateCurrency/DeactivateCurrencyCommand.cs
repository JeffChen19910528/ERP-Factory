using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Application.Currencies.Commands.DeactivateCurrency;

public sealed record DeactivateCurrencyCommand(Guid CurrencyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Currency";
    public string EntityName => "Currency";
    public string Action => "Deactivate";
    public string? EntityId => CurrencyId.ToString();
}

public sealed class DeactivateCurrencyCommandValidator : AbstractValidator<DeactivateCurrencyCommand>
{
    public DeactivateCurrencyCommandValidator() => RuleFor(x => x.CurrencyId).NotEmpty();
}

public sealed class DeactivateCurrencyCommandHandler(
    CurrencyRepository currencyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateCurrencyCommand>
{
    public async Task Handle(DeactivateCurrencyCommand request, CancellationToken cancellationToken)
    {
        var currency = await currencyRepository.GetByIdAsync(request.CurrencyId, cancellationToken)
            ?? throw new EntityNotFoundException("Currency", request.CurrencyId);

        currency.Deactivate(currentUser.UserId);
        currencyRepository.Update(currency);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
