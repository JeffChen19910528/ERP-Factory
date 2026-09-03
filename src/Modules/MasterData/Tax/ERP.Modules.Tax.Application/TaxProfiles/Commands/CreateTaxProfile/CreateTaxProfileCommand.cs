using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Tax.Domain.TaxProfiles;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Tax.Application.TaxProfiles.Commands.CreateTaxProfile;

public sealed record CreateTaxProfileCommand(string Code, string Name, TaxType Type) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Tax";
    public string EntityName => "TaxProfile";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateTaxProfileCommandValidator : AbstractValidator<CreateTaxProfileCommand>
{
    public CreateTaxProfileCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type).IsInEnum();
    }
}

public sealed class CreateTaxProfileCommandHandler(
    ITaxProfileRepository taxProfileRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateTaxProfileCommand, Guid>
{
    public async Task<Guid> Handle(CreateTaxProfileCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Tax Profile.");

        if (await taxProfileRepository.CodeExistsAsync(companyId, request.Code, cancellationToken))
        {
            throw new DomainException("TAX_PROFILE_CODE_TAKEN", $"Tax profile code '{request.Code}' already exists in this company.");
        }

        var profile = TaxProfile.Create(currentUser.TenantId, companyId, request.Code, request.Name, request.Type, currentUser.UserId);

        taxProfileRepository.Add(profile);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return profile.Id;
    }
}
