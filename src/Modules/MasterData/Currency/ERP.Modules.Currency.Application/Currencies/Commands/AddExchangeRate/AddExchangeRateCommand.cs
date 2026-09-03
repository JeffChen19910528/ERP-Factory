using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Application.Currencies.Commands.AddExchangeRate;

public sealed record AddExchangeRateCommand(Guid CurrencyId, DateOnly EffectiveDate, decimal Rate) : ICommand, IAuditableCommand
{
    public string ModuleName => "Currency";
    public string EntityName => "Currency";
    public string Action => "AddExchangeRate";
    public string? EntityId => CurrencyId.ToString();
}

public sealed class AddExchangeRateCommandValidator : AbstractValidator<AddExchangeRateCommand>
{
    public AddExchangeRateCommandValidator()
    {
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.Rate).GreaterThan(0);
    }
}

public sealed class AddExchangeRateCommandHandler(
    CurrencyRepository currencyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddExchangeRateCommand>
{
    public async Task Handle(AddExchangeRateCommand request, CancellationToken cancellationToken)
    {
        var currency = await currencyRepository.GetByIdAsync(request.CurrencyId, cancellationToken)
            ?? throw new EntityNotFoundException("Currency", request.CurrencyId);

        currency.AddExchangeRate(request.EffectiveDate, request.Rate, currentUser.UserId);
        currencyRepository.Update(currency);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
