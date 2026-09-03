namespace ERP.Modules.Finance.Application.TaxPosting.Dtos;

public sealed record TaxAccountMappingDto(
    Guid Id, Guid CompanyId, Guid TaxProfileId, string Direction, Guid AccountId, bool IsActive, DateTimeOffset CreatedAt);

public sealed record TaxPostingPreviewDto(
    bool IsExempt,
    string? ExemptReason,
    Guid? TaxProfileId,
    decimal TaxRate,
    decimal TaxableAmount,
    decimal TaxAmount,
    Guid? TaxAccountId,
    string ExpectedIdempotencyKey,
    bool AlreadyPosted);

public sealed record TaxPostingDto(
    Guid Id,
    Guid CompanyId,
    string PostingNumber,
    string Direction,
    string SourceReferenceType,
    Guid SourceReferenceId,
    Guid? TaxProfileId,
    decimal TaxRate,
    decimal TaxableAmount,
    decimal TaxAmount,
    Guid? CurrencyId,
    Guid FiscalPeriodId,
    DateOnly PostingDate,
    Guid TaxAccountId,
    string Status,
    Guid? VoucherId,
    Guid? ReversalVoucherId,
    string? ReversalReason,
    string? SkipReason,
    Guid? AdjustmentOfTaxPostingId,
    string? AdjustmentReason,
    Guid? TaxSettlementId,
    string? Description,
    DateTimeOffset CreatedAt);

public sealed record TaxPeriodStatusDto(Guid FiscalPeriodId, string PeriodStatus, bool IsOpen);

public sealed record TaxSettlementStatusDto(
    bool HasSettlement, Guid? TaxSettlementId, string? Status, decimal? TotalInputTax, decimal? TotalOutputTax, decimal? NetAmount);

public sealed record TaxSettlementPreviewDto(
    Guid FiscalPeriodId, Guid TaxProfileId, decimal TotalInputTax, decimal TotalOutputTax, decimal NetAmount,
    IReadOnlyList<Guid> EligibleTaxPostingIds);

public sealed record TaxSettlementDto(
    Guid Id,
    Guid CompanyId,
    string SettlementNumber,
    Guid FiscalPeriodId,
    Guid TaxProfileId,
    DateOnly SettlementDate,
    decimal TotalInputTax,
    decimal TotalOutputTax,
    decimal NetAmount,
    Guid ClearingAccountId,
    IReadOnlyList<Guid> IncludedTaxPostingIds,
    string Status,
    Guid? VoucherId,
    Guid? ReversalVoucherId,
    string? ReversalReason,
    DateTimeOffset CreatedAt);
