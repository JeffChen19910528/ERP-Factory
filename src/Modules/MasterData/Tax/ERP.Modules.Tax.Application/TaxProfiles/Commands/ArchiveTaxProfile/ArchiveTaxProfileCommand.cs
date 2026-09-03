using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Commands.ArchiveTaxProfile;

public sealed record ArchiveTaxProfileCommand(Guid TaxProfileId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Tax";
    public string EntityName => "TaxProfile";
    public string Action => "Archive";
    public string? EntityId => TaxProfileId.ToString();
}

public sealed class ArchiveTaxProfileCommandValidator : AbstractValidator<ArchiveTaxProfileCommand>
{
    public ArchiveTaxProfileCommandValidator() => RuleFor(x => x.TaxProfileId).NotEmpty();
}

public sealed class ArchiveTaxProfileCommandHandler(
    ITaxProfileRepository taxProfileRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveTaxProfileCommand>
{
    public async Task Handle(ArchiveTaxProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await taxProfileRepository.GetByIdAsync(request.TaxProfileId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxProfile", request.TaxProfileId);

        profile.Archive(currentUser.UserId);
        taxProfileRepository.Update(profile);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
