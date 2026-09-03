using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Commands.AddTaxRate;

public sealed record AddTaxRateCommand(Guid TaxProfileId, decimal Rate, DateOnly EffectiveDate, DateOnly? ExpiryDate)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Tax";
    public string EntityName => "TaxProfile";
    public string Action => "AddRate";
    public string? EntityId => TaxProfileId.ToString();
}

public sealed class AddTaxRateCommandValidator : AbstractValidator<AddTaxRateCommand>
{
    public AddTaxRateCommandValidator()
    {
        RuleFor(x => x.TaxProfileId).NotEmpty();
        RuleFor(x => x.Rate).GreaterThanOrEqualTo(0);
    }
}

public sealed class AddTaxRateCommandHandler(
    ITaxProfileRepository taxProfileRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<AddTaxRateCommand>
{
    public async Task Handle(AddTaxRateCommand request, CancellationToken cancellationToken)
    {
        var profile = await taxProfileRepository.GetByIdAsync(request.TaxProfileId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxProfile", request.TaxProfileId);

        profile.AddRate(request.Rate, request.EffectiveDate, request.ExpiryDate, currentUser.UserId);
        taxProfileRepository.Update(profile);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
