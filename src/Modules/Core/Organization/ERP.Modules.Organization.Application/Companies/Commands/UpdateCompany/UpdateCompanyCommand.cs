using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Companies;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Companies.Commands.UpdateCompany;

public sealed record UpdateCompanyCommand(Guid CompanyId, string Name, string? ShortName, string? EnglishName, string? LegalName)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Company";
    public string Action => "Update";
    public string? EntityId => CompanyId.ToString();
}

public sealed class UpdateCompanyCommandValidator : AbstractValidator<UpdateCompanyCommand>
{
    public UpdateCompanyCommandValidator()
    {
        RuleFor(x => x.CompanyId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().Length(2, 200);
    }
}

public sealed class UpdateCompanyCommandHandler(
    ICompanyRepository companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<UpdateCompanyCommand>
{
    public async Task Handle(UpdateCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(request.CompanyId, cancellationToken)
            ?? throw new EntityNotFoundException("Company", request.CompanyId);

        company.Update(request.Name, request.ShortName, request.EnglishName, request.LegalName, currentUser.UserId);
        companyRepository.Update(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
