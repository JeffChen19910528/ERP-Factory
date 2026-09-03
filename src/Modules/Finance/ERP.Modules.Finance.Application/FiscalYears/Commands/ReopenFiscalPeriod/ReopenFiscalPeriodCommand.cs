using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FiscalYears.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.FiscalYears.Commands.ReopenFiscalPeriod;

/// <summary>Reopen is a deliberately separate, more sensitive permission than Close/Lock (Business Rule 3,
/// docs/specifications/usecases/finance/GeneralLedger.md) - reopening a Closed period for correction is a
/// controlled exception, not routine work.</summary>
public sealed record ReopenFiscalPeriodCommand(Guid FiscalYearId, Guid FiscalPeriodId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FiscalPeriod";
    public string Action => "Reopen";
    public string? EntityId => FiscalPeriodId.ToString();
}

public sealed class ReopenFiscalPeriodCommandValidator : AbstractValidator<ReopenFiscalPeriodCommand>
{
    public ReopenFiscalPeriodCommandValidator()
    {
        RuleFor(x => x.FiscalYearId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
    }
}

public sealed class ReopenFiscalPeriodCommandHandler(
    IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<ReopenFiscalPeriodCommand>
{
    public async Task Handle(ReopenFiscalPeriodCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(request.FiscalYearId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", request.FiscalYearId);

        fiscalYear.EnsureBelongsToCompany(companyId);
        fiscalYear.ReopenFiscalPeriod(request.FiscalPeriodId, currentUser.UserId);

        fiscalYearRepository.Update(fiscalYear);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
