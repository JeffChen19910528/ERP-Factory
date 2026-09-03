using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Companies;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Companies.Commands.ArchiveCompany;

public sealed record ArchiveCompanyCommand(Guid CompanyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Company";
    public string Action => "Archive";
    public string? EntityId => CompanyId.ToString();
}

public sealed class ArchiveCompanyCommandValidator : AbstractValidator<ArchiveCompanyCommand>
{
    public ArchiveCompanyCommandValidator() => RuleFor(x => x.CompanyId).NotEmpty();
}

public sealed class ArchiveCompanyCommandHandler(
    ICompanyRepository companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ArchiveCompanyCommand>
{
    public async Task Handle(ArchiveCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(request.CompanyId, cancellationToken)
            ?? throw new EntityNotFoundException("Company", request.CompanyId);

        company.Archive(currentUser.UserId);
        companyRepository.Update(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
