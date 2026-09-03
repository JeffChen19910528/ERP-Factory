using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Commands.DeactivateTaxProfile;

public sealed record DeactivateTaxProfileCommand(Guid TaxProfileId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Tax";
    public string EntityName => "TaxProfile";
    public string Action => "Deactivate";
    public string? EntityId => TaxProfileId.ToString();
}

public sealed class DeactivateTaxProfileCommandValidator : AbstractValidator<DeactivateTaxProfileCommand>
{
    public DeactivateTaxProfileCommandValidator() => RuleFor(x => x.TaxProfileId).NotEmpty();
}

public sealed class DeactivateTaxProfileCommandHandler(
    ITaxProfileRepository taxProfileRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateTaxProfileCommand>
{
    public async Task Handle(DeactivateTaxProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await taxProfileRepository.GetByIdAsync(request.TaxProfileId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxProfile", request.TaxProfileId);

        profile.Deactivate(currentUser.UserId);
        taxProfileRepository.Update(profile);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
