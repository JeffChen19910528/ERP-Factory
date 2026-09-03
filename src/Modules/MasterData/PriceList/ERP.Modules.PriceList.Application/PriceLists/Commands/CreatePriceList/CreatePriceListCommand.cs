using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using PriceListAggregate = global::ERP.Modules.PriceList.Domain.PriceLists.PriceList;
using PriceListRepository = global::ERP.Modules.PriceList.Domain.PriceLists.IPriceListRepository;
using PriceListType = global::ERP.Modules.PriceList.Domain.PriceLists.PriceListType;

namespace ERP.Modules.PriceList.Application.PriceLists.Commands.CreatePriceList;

public sealed record CreatePriceListCommand(
    string Code, string Name, PriceListType Type, Guid CurrencyId, DateOnly EffectiveFrom, DateOnly? EffectiveTo)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "PriceList";
    public string EntityName => "PriceList";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreatePriceListCommandValidator : AbstractValidator<CreatePriceListCommand>
{
    public CreatePriceListCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
        RuleFor(x => x.CurrencyId).NotEmpty();
    }
}

public sealed class CreatePriceListCommandHandler(
    PriceListRepository priceListRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreatePriceListCommand, Guid>
{
    public async Task<Guid> Handle(CreatePriceListCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Price List.");

        if (await priceListRepository.CodeExistsAsync(companyId, request.Code, cancellationToken))
        {
            throw new DomainException("PRICE_LIST_CODE_TAKEN", $"Price list code '{request.Code}' already exists in this company.");
        }

        var priceList = PriceListAggregate.Create(
            currentUser.TenantId, companyId, request.Code, request.Name, request.Type, request.CurrencyId,
            request.EffectiveFrom, request.EffectiveTo, currentUser.UserId);

        priceListRepository.Add(priceList);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return priceList.Id;
    }
}
