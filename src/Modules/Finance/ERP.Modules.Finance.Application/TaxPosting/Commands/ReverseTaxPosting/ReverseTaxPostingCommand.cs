using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.Modules.Finance.Application.Vouchers.Commands.ReverseVoucher;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using TaxPostingStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingStatus;

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.ReverseTaxPosting;

/// <summary>Creates a real accounting reversal through the pre-existing ReverseVoucherCommand - never a
/// delete, never an edit of the original Voucher. Mirrors ReverseRevaluationRunCommand exactly.</summary>
public sealed record ReverseTaxPostingCommand(Guid TaxPostingId, string ReversalReason, DateOnly ReversalPostingDate)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxPosting";
    public string Action => "Reverse";
    public string? EntityId => TaxPostingId.ToString();
}

public sealed class ReverseTaxPostingCommandValidator : AbstractValidator<ReverseTaxPostingCommand>
{
    public ReverseTaxPostingCommandValidator()
    {
        RuleFor(x => x.TaxPostingId).NotEmpty();
        RuleFor(x => x.ReversalReason).NotEmpty().MaximumLength(1000);
    }
}

public sealed class ReverseTaxPostingCommandHandler(
    ITaxPostingRepository postingRepository, IFiscalYearRepository fiscalYearRepository, ISender sender, IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<ReverseTaxPostingCommand>
{
    public async Task Handle(ReverseTaxPostingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to reverse a Tax Posting.");

        var posting = await postingRepository.GetByIdAsync(request.TaxPostingId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxPosting", request.TaxPostingId);
        posting.EnsureBelongsToCompany(companyId);

        if (posting.Status != TaxPostingStatus.Posted || posting.VoucherId is null)
        {
            throw new BusinessRuleViolationException("TAX_POSTING_INVALID_TRANSITION", "Only a Posted Tax Posting with a Voucher can be Reversed.");
        }

        // A reversal is itself a new posting - the Posting's own Fiscal Period must still be Open.
        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, posting.FiscalPeriodId, cancellationToken);

        var reversalVoucherId = await sender.Send(
            new ReverseVoucherCommand(posting.VoucherId.Value, request.ReversalPostingDate), cancellationToken);

        posting.Reverse(reversalVoucherId, request.ReversalReason, currentUser.UserId);

        postingRepository.Update(posting);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
