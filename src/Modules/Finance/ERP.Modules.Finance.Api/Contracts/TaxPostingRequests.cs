using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;

namespace ERP.Modules.Finance.Api.Contracts;

public sealed record CreateTaxAccountMappingRequest(Guid TaxProfileId, TaxDirection Direction, Guid AccountId);

public sealed record UpdateTaxAccountMappingRequest(Guid AccountId);

public sealed record PreviewTaxPostingRequest(
    TaxDirection Direction, string SourceReferenceType, Guid SourceReferenceId, Guid? TaxProfileId, decimal TaxableAmount,
    Guid? CurrencyId, Guid FiscalPeriodId, DateOnly PostingDate);

public sealed record PostTaxPostingRequest(
    TaxDirection Direction, string SourceReferenceType, Guid SourceReferenceId, Guid? TaxProfileId, decimal TaxableAmount,
    Guid ContraAccountId, Guid? CurrencyId, Guid FiscalPeriodId, DateOnly PostingDate, string? Description);

public sealed record AdjustTaxPostingRequest(
    Guid AdjustmentSourceReferenceId, decimal AdjustmentTaxAmount, Guid ContraAccountId, Guid FiscalPeriodId, DateOnly PostingDate,
    string Reason);

public sealed record ReverseTaxPostingRequest(string ReversalReason, DateOnly ReversalPostingDate);

public sealed record CreateTaxSettlementRequest(Guid FiscalPeriodId, Guid TaxProfileId, DateOnly SettlementDate, Guid ClearingAccountId);

public sealed record ReverseTaxSettlementRequest(string ReversalReason, DateOnly ReversalPostingDate);
