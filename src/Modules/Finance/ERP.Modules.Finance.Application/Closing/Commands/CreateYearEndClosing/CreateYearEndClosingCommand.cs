using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.FiscalYears.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using ClosingType = global::ERP.Modules.Finance.Domain.Closing.ClosingType;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IYearEndClosingRepository = global::ERP.Modules.Finance.Domain.Closing.IYearEndClosingRepository;
using YearEndClosingAggregate = global::ERP.Modules.Finance.Domain.Closing.YearEndClosing;

namespace ERP.Modules.Finance.Application.Closing.Commands.CreateYearEndClosing;

/// <summary>Persists a Draft YearEndClosing row - readiness ("every Period already Closed via its own Executed
/// PeriodClose") is delegated to FiscalYear.PrepareClosing's own guards at Execute, not duplicated here
/// (Business Rule 6, docs/specifications/usecases/finance/FinancialClosing.md).</summary>
public sealed record CreateYearEndClosingCommand(Guid FiscalYearId, ClosingType ClosingType, string Reason) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "YearEndClosing";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateYearEndClosingCommandValidator : AbstractValidator<CreateYearEndClosingCommand>
{
    public CreateYearEndClosingCommandValidator()
    {
        RuleFor(x => x.FiscalYearId).NotEmpty();
        RuleFor(x => x.ClosingType).Must(t => t is ClosingType.YearClose or ClosingType.YearReopen)
            .WithMessage("A Year-End Closing's own Closing Type must be YearClose or YearReopen.");
        RuleFor(x => x.Reason).NotEmpty();
    }
}

public sealed class CreateYearEndClosingCommandHandler(
    IYearEndClosingRepository yearEndClosingRepository, IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateYearEndClosingCommand, Guid>
{
    public async Task<Guid> Handle(CreateYearEndClosingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Year-End Closing.");

        var fiscalYear = await fiscalYearRepository.GetByIdAsync(request.FiscalYearId, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalYear", request.FiscalYearId);

        fiscalYear.EnsureBelongsToCompany(companyId);

        var yearEndClosing = YearEndClosingAggregate.Create(
            currentUser.TenantId, companyId, request.FiscalYearId, request.ClosingType, request.Reason, currentUser.UserId);

        yearEndClosingRepository.Add(yearEndClosing);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return yearEndClosing.Id;
    }
}
