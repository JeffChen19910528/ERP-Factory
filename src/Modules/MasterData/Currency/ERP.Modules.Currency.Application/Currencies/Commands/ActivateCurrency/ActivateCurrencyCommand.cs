using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Application.Currencies.Commands.ActivateCurrency;

public sealed record ActivateCurrencyCommand(Guid CurrencyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Currency";
    public string EntityName => "Currency";
    public string Action => "Activate";
    public string? EntityId => CurrencyId.ToString();
}

public sealed class ActivateCurrencyCommandValidator : AbstractValidator<ActivateCurrencyCommand>
{
    public ActivateCurrencyCommandValidator() => RuleFor(x => x.CurrencyId).NotEmpty();
}

public sealed class ActivateCurrencyCommandHandler(
    CurrencyRepository currencyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateCurrencyCommand>
{
    public async Task Handle(ActivateCurrencyCommand request, CancellationToken cancellationToken)
    {
        var currency = await currencyRepository.GetByIdAsync(request.CurrencyId, cancellationToken)
            ?? throw new EntityNotFoundException("Currency", request.CurrencyId);

        currency.Activate(currentUser.UserId);
        currencyRepository.Update(currency);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
