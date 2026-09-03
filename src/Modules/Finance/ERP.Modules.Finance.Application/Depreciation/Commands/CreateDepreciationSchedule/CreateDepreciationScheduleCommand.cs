using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Depreciation.Services;
using ERP.Modules.Finance.Application.FixedAssets.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using AssetCategoryStatus = global::ERP.Modules.Finance.Domain.FixedAssets.AssetCategoryStatus;
using DepreciationFrequency = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationFrequency;
using DepreciationMethod = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationMethod;
using DepreciationPeriodCalendarSlot = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationPeriodCalendarSlot;
using DepreciationScheduleAggregate = global::ERP.Modules.Finance.Domain.Depreciation.DepreciationSchedule;
using FixedAssetStatus = global::ERP.Modules.Finance.Domain.FixedAssets.FixedAssetStatus;
using IAssetCategoryRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IAssetCategoryRepository;
using IDepreciationScheduleRepository = global::ERP.Modules.Finance.Domain.Depreciation.IDepreciationScheduleRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IFixedAssetRepository = global::ERP.Modules.Finance.Domain.FixedAssets.IFixedAssetRepository;

namespace ERP.Modules.Finance.Application.Depreciation.Commands.CreateDepreciationSchedule;

public sealed record CreateDepreciationScheduleCommand(
    Guid FixedAssetId, DepreciationMethod Method, decimal ResidualValue, int? UsefulLifeMonths, decimal? DepreciationRate,
    decimal? TotalProductionUnits, DateOnly DepreciationStartDate, DepreciationFrequency Frequency) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "DepreciationSchedule";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateDepreciationScheduleCommandValidator : AbstractValidator<CreateDepreciationScheduleCommand>
{
    public CreateDepreciationScheduleCommandValidator()
    {
        RuleFor(x => x.FixedAssetId).NotEmpty();
        RuleFor(x => x.ResidualValue).GreaterThanOrEqualTo(0);
        RuleFor(x => x.DepreciationStartDate).NotEmpty();
    }
}

/// <summary>Validates the Asset/Category/one-Active-Schedule preconditions this Domain layer never touches a
/// repository for, resolves one DepreciationPeriodCalendarSlot per period (time-based) or a single placeholder
/// slot (Units of Production) via IFiscalYearRepository, then delegates the actual period generation to
/// DepreciationSchedule.Create (docs/specifications/usecases/finance/DepreciationManagement.md, Lifecycle -
/// Create Schedule).</summary>
public sealed class CreateDepreciationScheduleCommandHandler(
    IDepreciationScheduleRepository scheduleRepository, IFixedAssetRepository fixedAssetRepository, IAssetCategoryRepository categoryRepository,
    IFiscalYearRepository fiscalYearRepository, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateDepreciationScheduleCommand, Guid>
{
    public async Task<Guid> Handle(CreateDepreciationScheduleCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Depreciation Schedule.");

        var asset = await fixedAssetRepository.GetByIdAsync(request.FixedAssetId, cancellationToken)
            ?? throw new EntityNotFoundException("FixedAsset", request.FixedAssetId);
        asset.EnsureBelongsToCompany(companyId);

        if (asset.Status != FixedAssetStatus.InService)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_NOT_IN_SERVICE", "A Depreciation Schedule can only be created for an InService Fixed Asset.");
        }

        if (asset.CapitalizedCostAsPosted is null)
        {
            throw new BusinessRuleViolationException("FIXED_ASSET_NOT_CAPITALIZED", "A Depreciation Schedule requires the Fixed Asset's own posted Capitalized Cost.");
        }

        var category = await categoryRepository.GetByIdAsync(asset.AssetCategoryId, cancellationToken)
            ?? throw new EntityNotFoundException("AssetCategory", asset.AssetCategoryId);
        category.EnsureBelongsToCompany(companyId);

        if (category.Status != AssetCategoryStatus.Active || category.AccumulatedDepreciationAccountId is null || category.DepreciationExpenseAccountId is null)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_ACCOUNTS_NOT_CONFIGURED",
                "The Asset Category must be Active and have both an Accumulated Depreciation Account and a Depreciation Expense Account configured.");
        }

        var existing = await scheduleRepository.GetActiveByFixedAssetIdAsync(request.FixedAssetId, cancellationToken);
        if (existing is not null)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_SCHEDULE_ALREADY_EXISTS", "This Fixed Asset already has an Active Depreciation Schedule.");
        }

        var usefulLifeMonths = request.UsefulLifeMonths ?? category.DefaultUsefulLifeMonths;
        var capitalizationDate = asset.AcquisitionDate ?? request.DepreciationStartDate;

        var calendarSlots = request.Method == DepreciationMethod.UnitsOfProduction
            ? new List<DepreciationPeriodCalendarSlot> { await ResolveSlotAsync(companyId, request.DepreciationStartDate, null, cancellationToken) }
            : await GenerateTimeBasedSlotsAsync(companyId, request, usefulLifeMonths, cancellationToken);

        var schedule = DepreciationScheduleAggregate.Create(
            currentUser.TenantId, companyId, request.FixedAssetId, asset.AssetCategoryId, request.Method, asset.CapitalizedCostAsPosted.Value,
            request.ResidualValue, usefulLifeMonths, request.DepreciationRate, request.TotalProductionUnits, request.DepreciationStartDate,
            capitalizationDate, request.Frequency, calendarSlots, currentUser.UserId);

        scheduleRepository.Add(schedule);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return schedule.Id;
    }

    private async Task<List<DepreciationPeriodCalendarSlot>> GenerateTimeBasedSlotsAsync(
        Guid companyId, CreateDepreciationScheduleCommand request, int? usefulLifeMonths, CancellationToken cancellationToken)
    {
        if (usefulLifeMonths is null or <= 0)
        {
            throw new BusinessRuleViolationException(
                "DEPRECIATION_USEFUL_LIFE_REQUIRED", "Useful Life Months is required and must be positive for this Method.");
        }

        var monthsPerPeriod = request.Frequency switch
        {
            DepreciationFrequency.Monthly => 1,
            DepreciationFrequency.Quarterly => 3,
            DepreciationFrequency.Annually => 12,
            _ => 1
        };

        var totalPeriods = (int)Math.Ceiling(usefulLifeMonths.Value / (double)monthsPerPeriod);

        var slots = new List<DepreciationPeriodCalendarSlot>();
        var cursor = request.DepreciationStartDate;

        for (var i = 0; i < totalPeriods; i++)
        {
            var periodEnd = cursor.AddMonths(monthsPerPeriod).AddDays(-1);
            slots.Add(await ResolveSlotAsync(companyId, cursor, periodEnd, cancellationToken));
            cursor = periodEnd.AddDays(1);
        }

        return slots;
    }

    private async Task<DepreciationPeriodCalendarSlot> ResolveSlotAsync(
        Guid companyId, DateOnly periodStart, DateOnly? periodEnd, CancellationToken cancellationToken)
    {
        var fiscalYear = await fiscalYearRepository.GetByPeriodDateAsync(companyId, periodStart, cancellationToken)
            ?? throw new EntityNotFoundException("FiscalPeriod", periodStart.ToString());

        var fiscalPeriod = fiscalYear.Periods.FirstOrDefault(p => p.StartDate <= periodStart && p.EndDate >= periodStart)
            ?? throw new EntityNotFoundException("FiscalPeriod", periodStart.ToString());

        return new DepreciationPeriodCalendarSlot(fiscalPeriod.Id, periodStart, periodEnd);
    }
}
