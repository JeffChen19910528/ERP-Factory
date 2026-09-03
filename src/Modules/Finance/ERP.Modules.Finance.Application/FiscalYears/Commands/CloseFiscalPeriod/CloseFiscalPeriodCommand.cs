using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FiscalYears.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.FiscalYears.Commands.CloseFiscalPeriod;

public sealed record CloseFiscalPeriodCommand(Guid FiscalYearId, Guid FiscalPeriodId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FiscalPeriod";
    public string Action => "Close";
    public string? EntityId => FiscalPeriodId.ToString();
}

public sealed class CloseFiscalPeriodCommandValidator : AbstractValidator<CloseFiscalPeriodCommand>
{
    public CloseFiscalPeriodCommandValidator()
    {
        RuleFor(x => x.FiscalYearId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
    }
}

public sealed class CloseFiscalPeriodCommandHandler(
    IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CloseFiscalPeriodCommand>
{
    public async Task Handle(CloseFiscalPeriodCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(request.FiscalYearId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", request.FiscalYearId);

        fiscalYear.EnsureBelongsToCompany(companyId);
        fiscalYear.CloseFiscalPeriod(request.FiscalPeriodId, currentUser.UserId);

        fiscalYearRepository.Update(fiscalYear);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
