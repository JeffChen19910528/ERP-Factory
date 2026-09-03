using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Companies;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Companies.Commands.CreateCompany;

public sealed record CreateCompanyCommand(
    string Code,
    string Name,
    string BusinessNumber,
    string TaxNumber,
    Guid CurrencyId,
    Guid LanguageId,
    Guid CountryId,
    Guid TimezoneId) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Company";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateCompanyCommandValidator : AbstractValidator<CreateCompanyCommand>
{
    public CreateCompanyCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty().Length(2, 20);
        RuleFor(x => x.Name).NotEmpty().Length(2, 200);
        RuleFor(x => x.BusinessNumber).NotEmpty();
        RuleFor(x => x.TaxNumber).NotEmpty();
        RuleFor(x => x.CurrencyId).NotEmpty();
        RuleFor(x => x.LanguageId).NotEmpty();
        RuleFor(x => x.CountryId).NotEmpty();
        RuleFor(x => x.TimezoneId).NotEmpty();
    }
}

/// <summary>Currency/Language/Country/Timezone existence validation deferred to Phase 2 (see module README).</summary>
public sealed class CreateCompanyCommandHandler(
    ICompanyRepository companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateCompanyCommand, Guid>
{
    public async Task<Guid> Handle(CreateCompanyCommand request, CancellationToken cancellationToken)
    {
        if (await companyRepository.CodeExistsAsync(request.Code, cancellationToken))
        {
            throw new DomainException("COMPANY_CODE_TAKEN", $"Company code '{request.Code}' is already taken.");
        }

        if (await companyRepository.BusinessNumberExistsAsync(request.BusinessNumber, cancellationToken))
        {
            throw new DomainException("BUSINESS_NUMBER_TAKEN", $"Business number '{request.BusinessNumber}' is already registered.");
        }

        if (await companyRepository.TaxNumberExistsAsync(request.TaxNumber, cancellationToken))
        {
            throw new DomainException("TAX_NUMBER_TAKEN", $"Tax number '{request.TaxNumber}' is already registered.");
        }

        var company = Company.Create(
            currentUser.TenantId,
            request.Code,
            request.Name,
            request.BusinessNumber,
            request.TaxNumber,
            request.CurrencyId,
            request.LanguageId,
            request.CountryId,
            request.TimezoneId,
            currentUser.IsAuthenticated ? currentUser.UserId : Guid.Empty);

        companyRepository.Add(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return company.Id;
    }
}
