using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Organization.Domain.Companies;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;

namespace ERP.Modules.Organization.Application.Companies.Commands.SubmitCompanyForApproval;

public sealed record SubmitCompanyForApprovalCommand(Guid CompanyId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Organization";
    public string EntityName => "Company";
    public string Action => "SubmitForApproval";
    public string? EntityId => CompanyId.ToString();
}

public sealed class SubmitCompanyForApprovalCommandValidator : AbstractValidator<SubmitCompanyForApprovalCommand>
{
    public SubmitCompanyForApprovalCommandValidator() => RuleFor(x => x.CompanyId).NotEmpty();
}

/// <summary>Delegates to the generic Workflow engine is deferred (see module README) - direct state transition for now.</summary>
public sealed class SubmitCompanyForApprovalCommandHandler(
    ICompanyRepository companyRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<SubmitCompanyForApprovalCommand>
{
    public async Task Handle(SubmitCompanyForApprovalCommand request, CancellationToken cancellationToken)
    {
        var company = await companyRepository.GetByIdAsync(request.CompanyId, cancellationToken)
            ?? throw new EntityNotFoundException("Company", request.CompanyId);

        company.SubmitForApproval(currentUser.UserId);
        companyRepository.Update(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
