using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Companies;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Companies.Commands.DeactivateCompany;

public sealed record DeactivateCompanyCommand(Guid CompanyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Company";
    public string Action => "Deactivate";
    public string? EntityId => CompanyId.ToString();
}

public sealed class DeactivateCompanyCommandValidator : AbstractValidator<DeactivateCompanyCommand>
{
    public DeactivateCompanyCommandValidator() => RuleFor(x => x.CompanyId).NotEmpty();
}

public sealed class DeactivateCompanyCommandHandler(
    ICompanyRepository companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<DeactivateCompanyCommand>
{
    public async Task Handle(DeactivateCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(request.CompanyId, cancellationToken)
            ?? throw new EntityNotFoundException("Company", request.CompanyId);

        company.Deactivate(currentUser.UserId);
        companyRepository.Update(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
