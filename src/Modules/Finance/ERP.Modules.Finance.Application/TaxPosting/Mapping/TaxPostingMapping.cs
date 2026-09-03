using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using TaxAccountMappingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxAccountMapping;
using TaxPostingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;
using TaxSettlementAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlement;

namespace ERP.Modules.Finance.Application.TaxPosting.Mapping;

public static class TaxPostingMapping
{
    public static TaxAccountMappingDto ToDto(this TaxAccountMappingAggregate mapping) => new(
        mapping.Id, mapping.CompanyId, mapping.TaxProfileId, mapping.Direction.ToString(), mapping.AccountId, mapping.IsActive,
        mapping.CreatedAt);

    public static TaxPostingDto ToDto(this TaxPostingAggregate posting) => new(
        posting.Id,
        posting.CompanyId,
        posting.PostingNumber,
        posting.Direction.ToString(),
        posting.SourceReferenceType,
        posting.SourceReferenceId,
        posting.TaxProfileId,
        posting.TaxRate,
        posting.TaxableAmount,
        posting.TaxAmount,
        posting.CurrencyId,
        posting.FiscalPeriodId,
        posting.PostingDate,
        posting.TaxAccountId,
        posting.Status.ToString(),
        posting.VoucherId,
        posting.ReversalVoucherId,
        posting.ReversalReason,
        posting.SkipReason,
        posting.AdjustmentOfTaxPostingId,
        posting.AdjustmentReason,
        posting.TaxSettlementId,
        posting.Description,
        posting.CreatedAt);

    public static TaxSettlementDto ToDto(this TaxSettlementAggregate settlement) => new(
        settlement.Id,
        settlement.CompanyId,
        settlement.SettlementNumber,
        settlement.FiscalPeriodId,
        settlement.TaxProfileId,
        settlement.SettlementDate,
        settlement.TotalInputTax,
        settlement.TotalOutputTax,
        settlement.NetAmount,
        settlement.ClearingAccountId,
        settlement.IncludedTaxPostingIds,
        settlement.Status.ToString(),
        settlement.VoucherId,
        settlement.ReversalVoucherId,
        settlement.ReversalReason,
        settlement.CreatedAt);
}
