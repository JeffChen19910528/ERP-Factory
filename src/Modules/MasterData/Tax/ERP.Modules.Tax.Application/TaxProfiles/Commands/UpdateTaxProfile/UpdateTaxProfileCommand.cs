using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Commands.UpdateTaxProfile;

public sealed record UpdateTaxProfileCommand(Guid TaxProfileId, string Name) : ICommand, IAuditableCommand
{
    public string ModuleName => "Tax";
    public string EntityName => "TaxProfile";
    public string Action => "Update";
    public string? EntityId => TaxProfileId.ToString();
}

public sealed class UpdateTaxProfileCommandValidator : AbstractValidator<UpdateTaxProfileCommand>
{
    public UpdateTaxProfileCommandValidator()
    {
        RuleFor(x => x.TaxProfileId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
    }
}

public sealed class UpdateTaxProfileCommandHandler(
    ITaxProfileRepository taxProfileRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateTaxProfileCommand>
{
    public async Task Handle(UpdateTaxProfileCommand request, CancellationToken cancellationToken)
    {
        var profile = await taxProfileRepository.GetByIdAsync(request.TaxProfileId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxProfile", request.TaxProfileId);

        profile.Update(request.Name, currentUser.UserId);
        taxProfileRepository.Update(profile);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
