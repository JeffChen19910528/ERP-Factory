using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ITaxPostingNumberGenerator = global::ERP.Modules.Finance.Application.Common.Ports.ITaxPostingNumberGenerator;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;
using TaxPostingSourceTypes = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingSourceTypes;
using TaxPostingStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingStatus;

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.AdjustTaxPosting;

/// <summary>
/// Creates a new, explicitly auditable Tax Posting that adjusts an already-Posted one - never mutates the
/// original row (Business Rule: every tax adjustment must be explicitly auditable). A positive
/// AdjustmentTaxAmount increases the tax previously posted in the same direction; a negative one decreases it
/// (posted with the Debit/Credit sides reversed - a Credit to the Tax Account rather than a Debit, for
/// example). Posts through the identical TaxPostingPostingService/Voucher pipeline as an original posting,
/// into a caller-supplied Fiscal Period that may legitimately differ from the original posting's own Period
/// (that Period may since have closed).
/// </summary>
public sealed record AdjustTaxPostingCommand(
    Guid OriginalTaxPostingId, Guid AdjustmentSourceReferenceId, decimal AdjustmentTaxAmount, Guid ContraAccountId, Guid FiscalPeriodId,
    DateOnly PostingDate, string Reason) : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxPosting";
    public string Action => "Adjust";
    public string? EntityId => OriginalTaxPostingId.ToString();
}

public sealed class AdjustTaxPostingCommandValidator : AbstractValidator<AdjustTaxPostingCommand>
{
    public AdjustTaxPostingCommandValidator()
    {
        RuleFor(x => x.OriginalTaxPostingId).NotEmpty();
        RuleFor(x => x.AdjustmentSourceReferenceId).NotEmpty();
        RuleFor(x => x.AdjustmentTaxAmount).NotEqual(0m);
        RuleFor(x => x.ContraAccountId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.Reason).NotEmpty();
    }
}

public sealed class AdjustTaxPostingCommandHandler(
    ITaxPostingRepository postingRepository, ITaxPostingNumberGenerator numberGenerator, IFiscalYearRepository fiscalYearRepository,
    TaxPostingPostingService postingService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<AdjustTaxPostingCommand, Guid>
{
    public async Task<Guid> Handle(AdjustTaxPostingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to adjust a Tax Posting.");

        var original = await postingRepository.GetByIdAsync(request.OriginalTaxPostingId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxPosting", request.OriginalTaxPostingId);
        original.EnsureBelongsToCompany(companyId);

        if (original.Status != TaxPostingStatus.Posted)
        {
            throw new BusinessRuleViolationException("TAX_POSTING_ADJUSTMENT_REQUIRES_POSTED", "Only a Posted Tax Posting can be adjusted.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        var amount = Math.Abs(request.AdjustmentTaxAmount);
        var effectiveDirection = request.AdjustmentTaxAmount >= 0m
            ? original.Direction
            : original.Direction == TaxDirection.Input ? TaxDirection.Output : TaxDirection.Input;

        var postingNumber = await numberGenerator.NextAsync(companyId, cancellationToken);

        var adjustment = TaxPostingAggregate.Create(
            currentUser.TenantId, companyId, postingNumber, original.Direction, TaxPostingSourceTypes.TaxAdjustment,
            request.AdjustmentSourceReferenceId, original.TaxProfileId, original.TaxRate, amount, amount, original.CurrencyId,
            request.FiscalPeriodId, request.PostingDate, original.TaxAccountId, original.Id, request.Reason,
            $"Adjustment of Tax Posting {original.PostingNumber}", currentUser.UserId);

        postingRepository.Add(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var voucherId = await postingService.PostAsync(
            postingNumber, request.PostingDate, request.FiscalPeriodId, $"Tax Adjustment of {original.PostingNumber} - {request.Reason}",
            effectiveDirection, original.TaxAccountId, request.ContraAccountId, amount, original.CurrencyId, currentUser.UserId, cancellationToken);

        adjustment.Post(voucherId, currentUser.UserId);
        postingRepository.Update(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return adjustment.Id;
    }
}
