using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.ExchangeDifference.Services;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.Vouchers.Commands.ReverseVoucher;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using IRevaluationRunRepository = global::ERP.Modules.Finance.Domain.ExchangeDifference.IRevaluationRunRepository;
using RevaluationRunStatus = global::ERP.Modules.Finance.Domain.ExchangeDifference.RevaluationRunStatus;

namespace ERP.Modules.Finance.Application.ExchangeDifference.Commands.ReverseRevaluationRun;

/// <summary>Creates a real accounting reversal through the pre-existing ReverseVoucherCommand - never a
/// delete, never an edit of the original Voucher (docs/specifications/usecases/finance/
/// ExchangeDifferenceManagement.md, Lifecycle - "Reverse", Business Rule 14).</summary>
public sealed record ReverseRevaluationRunCommand(Guid RevaluationRunId, string ReversalReason, DateOnly ReversalPostingDate)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "RevaluationRun";
    public string Action => "Reverse";
    public string? EntityId => RevaluationRunId.ToString();
}

public sealed class ReverseRevaluationRunCommandValidator : AbstractValidator<ReverseRevaluationRunCommand>
{
    public ReverseRevaluationRunCommandValidator()
    {
        RuleFor(x => x.RevaluationRunId).NotEmpty();
        RuleFor(x => x.ReversalReason).NotEmpty().MaximumLength(1000)
            .WithMessage("A Reversal Reason is required.")
            .WithErrorCode("REVALUATION_RUN_REVERSAL_REASON_REQUIRED");
    }
}

public sealed class ReverseRevaluationRunCommandHandler(
    IRevaluationRunRepository runRepository, IFiscalYearRepository fiscalYearRepository, ISender sender, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ReverseRevaluationRunCommand>
{
    public async Task Handle(ReverseRevaluationRunCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var run = await runRepository.GetByIdAsync(request.RevaluationRunId, cancellationToken)
            ?? throw new EntityNotFoundException("RevaluationRun", request.RevaluationRunId);
        run.EnsureBelongsToCompany(companyId);

        if (run.Status != RevaluationRunStatus.Posted || run.VoucherId is null)
        {
            throw new BusinessRuleViolationException(
                "REVALUATION_RUN_INVALID_TRANSITION", "Only a Posted Revaluation Run with a Voucher can be Reversed.");
        }

        // Business Rule 4: a reversal is itself a new posting - the Run's Fiscal Period must still be Open.
        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, run.FiscalPeriodId, cancellationToken);

        var reversalVoucherId = await sender.Send(
            new ReverseVoucherCommand(run.VoucherId.Value, request.ReversalPostingDate), cancellationToken);

        run.Reverse(reversalVoucherId, request.ReversalReason, currentUser.UserId);

        runRepository.Update(run);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
