using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Companies;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Companies.Commands.SuspendCompany;

public sealed record SuspendCompanyCommand(Guid CompanyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Company";
    public string Action => "Suspend";
    public string? EntityId => CompanyId.ToString();
}

public sealed class SuspendCompanyCommandValidator : AbstractValidator<SuspendCompanyCommand>
{
    public SuspendCompanyCommandValidator() => RuleFor(x => x.CompanyId).NotEmpty();
}

public sealed class SuspendCompanyCommandHandler(
    ICompanyRepository companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SuspendCompanyCommand>
{
    public async Task Handle(SuspendCompanyCommand request, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(request.CompanyId, cancellationToken)
            ?? throw new EntityNotFoundException("Company", request.CompanyId);

        company.Suspend(currentUser.UserId);
        companyRepository.Update(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
