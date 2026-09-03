using ERP.Modules.Finance.Domain.TaxPosting.Events;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;

namespace ERP.Modules.Finance.Domain.TaxPosting;

/// <summary>
/// Aggregate Root. Company-owned - one tax accounting posting derived from a single source transaction
/// (a Supplier Invoice/AP line, a Customer Invoice/AR line, or an explicit adjustment). Distinct from Tax
/// master data (TaxProfile/TaxRate - the rate catalog) and from the Tax Calculation Result the Application
/// layer computes at Preview time - this aggregate is the accounting-posting record only, never a rate or a
/// calculation engine.
///
/// Never updates General Ledger directly: Post only ever records a VoucherId reference; the real accounting
/// Voucher is created and Posted by the Application-layer posting service exclusively through
/// CreateVoucherCommand/VoucherPostingService.PostAsync - the identical boundary Exchange Difference, AP, AR
/// and every other Phase 7 Finance feature already respects.
///
/// "Tax Period" is not a new concept: every fiscal-period reference here IS the existing Financial Closing
/// FiscalPeriod - this aggregate never duplicates period control.
/// </summary>
public sealed class TaxPosting : CompanyOwnedAggregateRoot<Guid>
{
    public string PostingNumber { get; private set; } = null!;

    public TaxDirection Direction { get; private set; }

    /// <summary>e.g. "Finance.SupplierInvoice", "Finance.CustomerInvoice", "Finance.TaxAdjustment" - the source
    /// document type this posting was derived from.</summary>
    public string SourceReferenceType { get; private set; } = null!;

    public Guid SourceReferenceId { get; private set; }

    /// <summary>A reference into Tax master data only - never duplicated here.</summary>
    public Guid? TaxProfileId { get; private set; }

    /// <summary>Snapshotted at calculation time (Preview) - never re-read live from the Tax module once
    /// Created, so a historical posting stays reproducible even if the Tax Profile's rate later changes.</summary>
    public decimal TaxRate { get; private set; }

    public decimal TaxableAmount { get; private set; }

    public decimal TaxAmount { get; private set; }

    /// <summary>Nullable: AP/AR invoices in this platform carry no Currency of their own (a documented,
    /// pre-existing platform limitation - see Exchange Difference's own "AP/AR invoices carry no currency"
    /// note), so a Tax Posting sourced from one has none either. Set only when the source transaction itself
    /// carries a Currency.</summary>
    public Guid? CurrencyId { get; private set; }

    public Guid FiscalPeriodId { get; private set; }

    public DateOnly PostingDate { get; private set; }

    /// <summary>Resolved from TaxAccountMapping and snapshotted at Create time - an ordinary Chart of Accounts
    /// Account. Input Tax routes to the configured tax-receivable Account; Output Tax to the configured
    /// tax-payable Account.</summary>
    public Guid TaxAccountId { get; private set; }

    public TaxPostingStatus Status { get; private set; }

    /// <summary>A reference only, never a second posting engine.</summary>
    public Guid? VoucherId { get; private set; }

    public Guid? ReversalVoucherId { get; private set; }

    public string? ReversalReason { get; private set; }

    public string? SkipReason { get; private set; }

    /// <summary>Set only on an adjustment-type posting (SourceReferenceType == "Finance.TaxAdjustment"),
    /// linking back to the original TaxPosting being adjusted - Business Rule: every tax adjustment must be
    /// explicitly auditable and traceable to what it adjusts.</summary>
    public Guid? AdjustmentOfTaxPostingId { get; private set; }

    public string? AdjustmentReason { get; private set; }

    /// <summary>Set once this posting has been included in a Settled TaxSettlement; cleared if that Settlement
    /// is Reversed. Application-layer eligibility guard against double-settling the same posting.</summary>
    public Guid? TaxSettlementId { get; private set; }

    public string? Description { get; private set; }

    /// <summary>
    /// NULL unless this posting is Posted. Backed by a filtered unique index on (CompanyId, PostedIdempotencyKey)
    /// WHERE PostedIdempotencyKey IS NOT NULL - the real database-level guarantee that the same source
    /// transaction is never posted twice, identical in shape and rationale to
    /// RevaluationResult.PostedIdempotencyKey. Cleared by an explicit Reversal so the source transaction can
    /// legitimately be re-posted (e.g. after correcting the original error) only through a fresh, explicit flow.
    /// </summary>
    public string? PostedIdempotencyKey { get; private set; }

    private TaxPosting()
    {
    }

    private TaxPosting(
        Guid id, Guid tenantId, Guid companyId, string postingNumber, TaxDirection direction, string sourceReferenceType,
        Guid sourceReferenceId, Guid? taxProfileId, decimal taxRate, decimal taxableAmount, decimal taxAmount, Guid? currencyId,
        Guid fiscalPeriodId, DateOnly postingDate, Guid taxAccountId, Guid? adjustmentOfTaxPostingId, string? adjustmentReason,
        string? description, Guid createdBy)
        : base(id, tenantId, companyId)
    {
        PostingNumber = postingNumber;
        Direction = direction;
        SourceReferenceType = sourceReferenceType;
        SourceReferenceId = sourceReferenceId;
        TaxProfileId = taxProfileId;
        TaxRate = taxRate;
        TaxableAmount = taxableAmount;
        TaxAmount = taxAmount;
        CurrencyId = currencyId;
        FiscalPeriodId = fiscalPeriodId;
        PostingDate = postingDate;
        TaxAccountId = taxAccountId;
        AdjustmentOfTaxPostingId = adjustmentOfTaxPostingId;
        AdjustmentReason = adjustmentReason;
        Description = description;
        Status = TaxPostingStatus.Draft;
        MarkCreated(createdBy);
    }

    /// <summary>Builds the idempotency key a posting WOULD claim if Posted - "{SourceReferenceType}|
    /// {SourceReferenceId}", computed identically at Preview time (to detect an already-posted source) and at
    /// Post time (to claim it).</summary>
    public static string BuildIdempotencyKey(string sourceReferenceType, Guid sourceReferenceId) =>
        $"{sourceReferenceType}|{sourceReferenceId}";

    public string ExpectedIdempotencyKey => BuildIdempotencyKey(SourceReferenceType, SourceReferenceId);

    /// <summary>Persists a Draft posting from an already-computed calculation (TaxPostingCalculationService).
    /// This factory performs no rate lookup and no rounding of its own - it only snapshots what the
    /// Application-layer Preview already determined.</summary>
    public static TaxPosting Create(
        Guid tenantId, Guid companyId, string postingNumber, TaxDirection direction, string sourceReferenceType, Guid sourceReferenceId,
        Guid? taxProfileId, decimal taxRate, decimal taxableAmount, decimal taxAmount, Guid? currencyId, Guid fiscalPeriodId,
        DateOnly postingDate, Guid taxAccountId, Guid? adjustmentOfTaxPostingId, string? adjustmentReason, string? description, Guid createdBy)
    {
        if (string.IsNullOrWhiteSpace(postingNumber))
        {
            throw new DomainException("TAX_POSTING_NUMBER_REQUIRED", "A Posting Number is required.");
        }

        if (string.IsNullOrWhiteSpace(sourceReferenceType) || sourceReferenceId == Guid.Empty)
        {
            throw new DomainException("TAX_POSTING_SOURCE_REFERENCE_REQUIRED", "A source transaction reference is required.");
        }

        if (fiscalPeriodId == Guid.Empty)
        {
            throw new DomainException("TAX_POSTING_FISCAL_PERIOD_REQUIRED", "A Fiscal Period is required.");
        }

        if (taxableAmount < 0m)
        {
            throw new DomainException("TAX_POSTING_TAXABLE_AMOUNT_INVALID", "A Taxable Amount cannot be negative.");
        }

        if (taxAmount < 0m)
        {
            throw new DomainException("TAX_POSTING_TAX_AMOUNT_INVALID", "A Tax Amount cannot be negative.");
        }

        var isAdjustment = string.Equals(sourceReferenceType, TaxPostingSourceTypes.TaxAdjustment, StringComparison.Ordinal);
        if (isAdjustment && adjustmentOfTaxPostingId is null)
        {
            throw new DomainException(
                "TAX_POSTING_ADJUSTMENT_REFERENCE_REQUIRED", "An adjustment posting must reference the Tax Posting it adjusts.");
        }

        if (isAdjustment && string.IsNullOrWhiteSpace(adjustmentReason))
        {
            throw new DomainException("TAX_POSTING_ADJUSTMENT_REASON_REQUIRED", "An adjustment reason is required.");
        }

        if (taxAmount > 0m && taxAccountId == Guid.Empty)
        {
            throw new DomainException(
                "TAX_POSTING_TAX_ACCOUNT_REQUIRED", "A Tax Account (from Tax Account Mapping) is required whenever a Tax Amount is posted.");
        }

        var posting = new TaxPosting(
            Guid.NewGuid(), tenantId, companyId, postingNumber.Trim(), direction, sourceReferenceType, sourceReferenceId, taxProfileId,
            taxRate, taxableAmount, taxAmount, currencyId, fiscalPeriodId, postingDate, taxAccountId, adjustmentOfTaxPostingId,
            adjustmentReason?.Trim(), description?.Trim(), createdBy);

        posting.RaiseDomainEvent(new TaxPostingCreated(posting.Id, tenantId, companyId, posting.PostingNumber, direction, sourceReferenceType, sourceReferenceId));
        return posting;
    }

    /// <summary>Business Rule (Idempotency at the aggregate level): a retried Post on an already-Posted row has
    /// no additional effect - it fails loudly rather than double-posting; the Application layer is expected to
    /// short-circuit an already-Posted source transaction before ever calling this.</summary>
    public void Post(Guid voucherId, Guid actorId)
    {
        if (Status != TaxPostingStatus.Draft)
        {
            throw new BusinessRuleViolationException("TAX_POSTING_INVALID_TRANSITION", "Only a Draft Tax Posting can be Posted.");
        }

        if (voucherId == Guid.Empty)
        {
            throw new DomainException("TAX_POSTING_VOUCHER_REQUIRED", "A Voucher reference is required to Post a Tax Posting.");
        }

        VoucherId = voucherId;
        Status = TaxPostingStatus.Posted;
        PostedIdempotencyKey = ExpectedIdempotencyKey;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxPostingPosted(Id, voucherId, TaxAmount));
    }

    /// <summary>Business Rule (Tax Exemption): a zero-rate or exempt source transaction is recorded for audit
    /// with no Voucher ever created - never fabricates a zero-amount posting line.</summary>
    public void Skip(string reason, Guid actorId)
    {
        if (Status != TaxPostingStatus.Draft)
        {
            throw new BusinessRuleViolationException("TAX_POSTING_INVALID_TRANSITION", "Only a Draft Tax Posting can be Skipped.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("TAX_POSTING_SKIP_REASON_REQUIRED", "A Skip Reason is required.");
        }

        SkipReason = reason.Trim();
        Status = TaxPostingStatus.Skipped;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxPostingSkipped(Id, SkipReason));
    }

    /// <summary>
    /// Posted -> Reversed. The reversing Voucher itself is created by the Application layer through the
    /// pre-existing Voucher reversal mechanism before this is called - never a delete, never an edit of the
    /// original Voucher. Clears PostedIdempotencyKey so the source transaction becomes legitimately re-postable
    /// only through a fresh, explicit flow, while every computed amount and the original Voucher reference stay
    /// untouched - the history row is preserved verbatim, the reversal recorded alongside it.
    /// </summary>
    public void Reverse(Guid reversalVoucherId, string reason, Guid actorId)
    {
        if (Status != TaxPostingStatus.Posted)
        {
            throw new BusinessRuleViolationException("TAX_POSTING_INVALID_TRANSITION", "Only a Posted Tax Posting can be Reversed.");
        }

        if (TaxSettlementId is not null)
        {
            throw new BusinessRuleViolationException(
                "TAX_POSTING_ALREADY_SETTLED", "A Tax Posting already included in a Tax Settlement cannot be reversed directly - reverse the Settlement first.");
        }

        if (reversalVoucherId == Guid.Empty)
        {
            throw new DomainException("TAX_POSTING_VOUCHER_REQUIRED", "A reversing Voucher reference is required.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("TAX_POSTING_REVERSAL_REASON_REQUIRED", "A Reversal Reason is required.");
        }

        ReversalVoucherId = reversalVoucherId;
        ReversalReason = reason.Trim();
        Status = TaxPostingStatus.Reversed;
        PostedIdempotencyKey = null;
        MarkUpdated(actorId);
        RaiseDomainEvent(new TaxPostingReversed(Id, reversalVoucherId, ReversalReason));
    }

    /// <summary>Called only by Application-layer Tax Settlement orchestration when a Settlement is Settled.</summary>
    public void AssignToSettlement(Guid taxSettlementId, Guid actorId)
    {
        if (Status != TaxPostingStatus.Posted)
        {
            throw new BusinessRuleViolationException(
                "TAX_POSTING_INVALID_TRANSITION", "Only a Posted Tax Posting can be included in a Tax Settlement.");
        }

        if (TaxSettlementId is not null)
        {
            throw new BusinessRuleViolationException(
                "TAX_POSTING_ALREADY_SETTLED", "This Tax Posting is already included in a Tax Settlement.");
        }

        TaxSettlementId = taxSettlementId;
        MarkUpdated(actorId);
    }

    /// <summary>Called only by Application-layer Tax Settlement orchestration when a Settlement is Reversed.</summary>
    public void ClearSettlement(Guid actorId)
    {
        TaxSettlementId = null;
        MarkUpdated(actorId);
    }
}

/// <summary>Well-known SourceReferenceType values a TaxPosting may carry.</summary>
public static class TaxPostingSourceTypes
{
    public const string SupplierInvoice = "Finance.SupplierInvoice";
    public const string CustomerInvoice = "Finance.CustomerInvoice";
    public const string TaxAdjustment = "Finance.TaxAdjustment";
}
