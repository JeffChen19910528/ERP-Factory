using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using FiscalYearAggregate = global::ERP.Modules.Finance.Domain.FiscalYears.FiscalYear;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;

namespace ERP.Modules.Finance.Application.FiscalYears.Commands.OpenFiscalYear;

/// <summary>Year Opening (Business Rule 2, docs/specifications/usecases/finance/GeneralLedger.md): validates
/// no date overlap against any existing Fiscal Year in the same Company, then generates PeriodCount
/// evenly-spaced FiscalPeriod children.</summary>
public sealed record OpenFiscalYearCommand(string Code, DateOnly StartDate, DateOnly EndDate, int PeriodCount = 12)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "FiscalYear";
    public string Action => "Open";
    public string? EntityId => null;
}

public sealed class OpenFiscalYearCommandValidator : AbstractValidator<OpenFiscalYearCommand>
{
    public OpenFiscalYearCommandValidator()
    {
        RuleFor(x => x.Code).NotEmpty();
        RuleFor(x => x.EndDate).GreaterThan(x => x.StartDate);
        RuleFor(x => x.PeriodCount).GreaterThanOrEqualTo(1);
    }
}

public sealed class OpenFiscalYearCommandHandler(
    IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<OpenFiscalYearCommand, Guid>
{
    public async Task<Guid> Handle(OpenFiscalYearCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to open a Fiscal Year.");

        var existingYears = await fiscalYearRepository.GetAllByCompanyAsync(companyId, cancellationToken);
        if (existingYears.Any(y => request.StartDate < y.EndDate && y.StartDate < request.EndDate))
        {
            throw new BusinessRuleViolationException(
                "FISCAL_YEAR_DATE_RANGE_OVERLAPS", "This date range overlaps an existing Fiscal Year for this Company.");
        }

        var fiscalYear = FiscalYearAggregate.Open(
            currentUser.TenantId, companyId, request.Code, request.StartDate, request.EndDate, request.PeriodCount, currentUser.UserId);

        fiscalYearRepository.Add(fiscalYear);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return fiscalYear.Id;
    }
}
