using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Commands.ActivateTaxProfile;

public sealed record ActivateTaxProfileCommand(Guid TaxProfileId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Tax";
    public string EntityName => "TaxProfile";
    public string Action => "Activate";
    public string? EntityId => TaxProfileId.ToString();
}

public sealed class ActivateTaxProfileCommandValidator : AbstractValidator<ActivateTaxProfileCommand>
{
    public ActivateTaxProfileCommandValidator() => RuleFor(x => x.TaxProfileId).NotEmpty();
}

public sealed class ActivateTaxProfileCommandHandler(
    ITaxProfileRepository taxProfileRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ActivateTaxProfileCommand>
{
    public async Task Handle(ActivateTaxProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await taxProfileRepository.GetByIdAsync(request.TaxProfileId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxProfile", request.TaxProfileId);

        profile.Activate(currentUser.UserId);
        taxProfileRepository.Update(profile);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
