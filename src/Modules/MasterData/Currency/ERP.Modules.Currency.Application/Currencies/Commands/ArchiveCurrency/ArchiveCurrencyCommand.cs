using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using CurrencyRepository = global::ERP.Modules.Currency.Domain.Currencies.ICurrencyRepository;

namespace ERP.Modules.Currency.Application.Currencies.Commands.ArchiveCurrency;

public sealed record ArchiveCurrencyCommand(Guid CurrencyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Currency";
    public string EntityName => "Currency";
    public string Action => "Archive";
    public string? EntityId => CurrencyId.ToString();
}

public sealed class ArchiveCurrencyCommandValidator : AbstractValidator<ArchiveCurrencyCommand>
{
    public ArchiveCurrencyCommandValidator() => RuleFor(x => x.CurrencyId).NotEmpty();
}

public sealed class ArchiveCurrencyCommandHandler(
    CurrencyRepository currencyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveCurrencyCommand>
{
    public async Task Handle(ArchiveCurrencyCommand request, CancellationToken cancellationToken)
    {
        var currency = await currencyRepository.GetByIdAsync(request.CurrencyId, cancellationToken)
            ?? throw new EntityNotFoundException("Currency", request.CurrencyId);

        currency.Archive(currentUser.UserId);
        currencyRepository.Update(currency);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
