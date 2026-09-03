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
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;
using TaxSettlementStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlementStatus;

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.ReverseTaxSettlement;

/// <summary>Reverses a Settled Tax Settlement's own Voucher through the pre-existing ReverseVoucherCommand,
/// and releases every included Tax Posting's own settlement claim so it becomes eligible for a fresh
/// Settlement again.</summary>
public sealed record ReverseTaxSettlementCommand(Guid TaxSettlementId, string ReversalReason, DateOnly ReversalPostingDate)
    : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxSettlement";
    public string Action => "Reverse";
    public string? EntityId => TaxSettlementId.ToString();
}

public sealed class ReverseTaxSettlementCommandValidator : AbstractValidator<ReverseTaxSettlementCommand>
{
    public ReverseTaxSettlementCommandValidator()
    {
        RuleFor(x => x.TaxSettlementId).NotEmpty();
        RuleFor(x => x.ReversalReason).NotEmpty().MaximumLength(1000);
    }
}

public sealed class ReverseTaxSettlementCommandHandler(
    ITaxSettlementRepository settlementRepository, ITaxPostingRepository postingRepository, IFiscalYearRepository fiscalYearRepository,
    ISender sender, IUnitOfWork unitOfWork, ICurrentUserContext currentUser) : IRequestHandler<ReverseTaxSettlementCommand>
{
    public async Task Handle(ReverseTaxSettlementCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to reverse a Tax Settlement.");

        var settlement = await settlementRepository.GetByIdAsync(request.TaxSettlementId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxSettlement", request.TaxSettlementId);
        settlement.EnsureBelongsToCompany(companyId);

        if (settlement.Status != TaxSettlementStatus.Settled || settlement.VoucherId is null)
        {
            throw new BusinessRuleViolationException(
                "TAX_SETTLEMENT_INVALID_TRANSITION", "Only a Settled Tax Settlement with a Voucher can be Reversed.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, settlement.FiscalPeriodId, cancellationToken);

        var reversalVoucherId = await sender.Send(
            new ReverseVoucherCommand(settlement.VoucherId.Value, request.ReversalPostingDate), cancellationToken);

        settlement.Reverse(reversalVoucherId, request.ReversalReason, currentUser.UserId);
        settlementRepository.Update(settlement);

        var includedPostings = await postingRepository.GetBySettlementIdAsync(settlement.Id, cancellationToken);
        foreach (var posting in includedPostings)
        {
            posting.ClearSettlement(currentUser.UserId);
            postingRepository.Update(posting);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
