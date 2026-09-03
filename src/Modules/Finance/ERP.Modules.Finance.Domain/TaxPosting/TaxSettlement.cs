using ERP.Modules.Finance.Domain.TaxPosting.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.TaxPosting;

/// <summary>
/// Aggregate Root. Company-owned - the periodic net settlement of accumulated Input Tax (receivable) against
/// Output Tax (payable) for one Tax Profile in one Fiscal Period (e.g. a VAT/GST return). Consolidates the
/// already-Posted TaxPosting rows for the period into a single balanced Voucher that clears the accumulated
/// tax accounts down to zero against a configured clearing Account - never a second posting engine, never a
/// direct General Ledger mutation.
///
/// DEVIATION: the included TaxPosting ids are stored as a comma-joined <see cref="IncludedTaxPostingIdsCsv"/>
/// string, the identical documented deviation RevaluationRun.ScopeAccountIdsCsv/DepreciationRun.ScopeAssetIdsCsv
/// already established - this codebase has no existing list-of-ids column convention to mirror instead.
/// </summary>
public sealed class TaxSettlement : CompanyOwnedAggregateRoot<Guid>
{
    public string SettlementNumber { get; private set; } = null!;

    public Guid FiscalPeriodId { get; private set; }

    public Guid TaxProfileId { get; private set; }

    public DateOnly SettlementDate { get; private set; }

    public decimal TotalInputTax { get; private set; }

    public decimal TotalOutputTax { get; private set; }

    /// <summary>Output - Input. Positive means net payable (an Output Tax liability remains after reclaiming
    /// Input Tax); negative means net refundable/reclaimable.</summary>
    public decimal NetAmount => TotalOutputTax - TotalInputTax;

    /// <summary>The ordinary Chart of Accounts clearing Account the net position posts against - resolved by
    /// the Application layer from TaxAccountMapping (Output mapping when NetAmount &gt;= 0, Input mapping
    /// otherwise), snapshotted here at Create time.</summary>
    public Guid ClearingAccountId { get; private set; }

    public string? IncludedTaxPostingIdsCsv { get; private set; }

    public IReadOnlyList<Guid> IncludedTaxPostingIds =>
        string.IsNullOrWhiteSpace(IncludedTaxPostingIdsCsv)
            ? []
            : IncludedTaxPostingIdsCsv.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(Guid.Parse).ToList();

    public TaxSettlementStatus Status { get; private set; }

    public Guid? VoucherId { get; private set; }

    public Guid? ReversalVoucherId { get; private set; }

    public string? ReversalReason { get; private set; }

    private TaxSettlement()
    {
    }

    private TaxSettlement(
        Guid id, Guid tenantId, Guid companyId, string settlementNumber, Guid fiscalPeriodId, Guid taxProfileId, DateOnly settlementDate,
        decimal totalInputTax, decimal totalOutputTax, Guid clearingAccountId, IReadOnlyList<Guid> includedTaxPostingIds, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        SettlementNumber = settlementNumber;
        FiscalPeriodId = fiscalPeriodId;
        TaxProfileId = taxProfileId;
        SettlementDate = settlementDate;
        TotalInputTax = totalInputTax;
        TotalOutputTax = totalOutputTax;
        ClearingAccountId = clearingAccountId;
        IncludedTaxPostingIdsCsv = includedTaxPostingIds.Count == 0 ? null : string.Join(',', includedTaxPostingIds);
        Status = TaxSettlementStatus.Draft;
        MarkCreated(createdBy);
    }

    public static TaxSettlement Create(
        Guid tenantId, Guid companyId, string settlementNumber, Guid fiscalPeriodId, Guid taxProfileId, DateOnly settlementDate,
        decimal totalInputTax, decimal totalOutputTax, Guid clearingAccountId, IReadOnlyList<Guid> includedTaxPostingIds, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(settlementNumber))
        {
            throw new DomainException("TAX_SETTLEMENT_NUMBER_REQUIRED", "A Settlement Number is required.");
        }

        if (fiscalPeriodId == Guid.Empty || taxProfileId == Guid.Empty)
        {
            throw new DomainException("TAX_SETTLEMENT_SCOPE_REQUIRED", "A Fiscal Period and a Tax Profile are both required.");
        }

        if (includedTaxPostingIds.Count == 0)
        {
            throw new BusinessRuleViolationException(
                "TAX_SETTLEMENT_NO_POSTINGS", "There are no eligible Posted Tax Postings for this Fiscal Period and Tax Profile.");
        }

        if (clearingAccountId == Guid.Empty)
        {
            throw new DomainException("TAX_SETTLEMENT_CLEARING_ACCOUNT_REQUIRED", "A clearing Account is required.");
        }

        var settlement = new TaxSettlement(
            Guid.NewGuid(), tenantId, companyId, settlementNumber.Trim(), fiscalPeriodId, taxProfileId, settlementDate, totalInputTax,
            totalOutputTax, clearingAccountId, includedTaxPostingIds, createdBy);

        settlement.RaiseDomainEvent(new TaxSettlementCreated(settlement.Id, tenantId, companyId, settlement.SettlementNumber, fiscalPeriodId));
        return settlement;
    }

    public void Settle(Guid voucherId, Guid actorId)
    {
        if (Status != TaxSettlementStatus.Draft)
        {
            throw new BusinessRuleViolationException("TAX_SETTLEMENT_INVALID_TRANSITION", "Only a Draft Tax Settlement can be Settled.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("TAX_SETTLEMENT_VOUCHER_REQUIRED", "A Voucher reference is required to Settle a Tax Settlement.");
        }

        VoucherId = voucherId;
        Status = TaxSettlementStatus.Settled;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxSettlementSettled(Id, voucherId, NetAmount));
    }

    public void Reverse(Guid reversalVoucherId, string reason, Guid actorId)
    {
        if (Status != TaxSettlementStatus.Settled)
        {
            throw new BusinessRuleViolationException("TAX_SETTLEMENT_INVALID_TRANSITION", "Only a Settled Tax Settlement can be Reversed.");
        }

        if (reversalVoucherId == Guid.Empty)
        {
            throw new DomainException("TAX_SETTLEMENT_VOUCHER_REQUIRED", "A reversing Voucher reference is required.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("TAX_SETTLEMENT_REVERSAL_REASON_REQUIRED", "A Reversal Reason is required.");
        }

        ReversalVoucherId = reversalVoucherId;
        ReversalReason = reason.Trim();
        Status = TaxSettlementStatus.Reversed;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxSettlementReversed(Id, reversalVoucherId, ReversalReason));
    }
}
