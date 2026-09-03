using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CurrencyAggregate = global::ERP.Modules.Currency.Domain.Currencies.Currency;
using CurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Application.Currencies.Commands.CreateCurrency;

public sealed record CreateCurrencyCommand(string Code, string Name, string Symbol, int DecimalPlaces) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Currency";
    public string EntityName => "Currency";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCurrencyCommandValidator : AbstractValidator<CreateCurrencyCommand>
{
    public CreateCurrencyCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Length(3);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Symbol).NotEmpty().MaximumLength(5);
        RuleFor(x => x.DecimalPlaces).InclusiveBetween(0, 6);
    }
}

public sealed class CreateCurrencyCommandHandler(
    CurrencyRepository currencyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCurrencyCommand, Guid>
{
    public async Task<Guid> Handle(CreateCurrencyCommand request, CancellationToken cancellationToken)
    {
        if (await currencyRepository.CodeExistsAsync(currentUser.TenantId, request.Code, cancellationToken))
        {
            throw new DomainException("CURRENCY_CODE_TAKEN", $"Currency code '{request.Code}' already exists.");
        }

        var currency = CurrencyAggregate.Create(
            currentUser.TenantId, request.Code, request.Name, request.Symbol, request.DecimalPlaces, currentUser.UserId);

        currencyRepository.Add(currency);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return currency.Id;
    }
}
