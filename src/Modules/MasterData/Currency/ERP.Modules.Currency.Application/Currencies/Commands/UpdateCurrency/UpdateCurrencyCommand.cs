using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Application.Currencies.Commands.UpdateCurrency;

public sealed record UpdateCurrencyCommand(Guid CurrencyId, string Name, string Symbol) : ICommand, IAuditableCommand
{
    public string ModuleName => "Currency";
    public string EntityName => "Currency";
    public string Action => "Update";
    public string? EntityId => CurrencyId.ToString();
}

public sealed class UpdateCurrencyCommandValidator : AbstractValidator<UpdateCurrencyCommand>
{
    public UpdateCurrencyCommandValidator()
    {
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Symbol).NotEmpty().MaximumLength(5);
    }
}

public sealed class UpdateCurrencyCommandHandler(
    CurrencyRepository currencyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateCurrencyCommand>
{
    public async Task Handle(UpdateCurrencyCommand request, CancellationToken cancellationToken)
    {
        var currency = await currencyRepository.GetByIdAsync(request.CurrencyId, cancellationToken)
            ?? throw new EntityNotFoundException("Currency", request.CurrencyId);

        currency.Update(request.Name, request.Symbol, currentUser.UserId);
        currencyRepository.Update(currency);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
