using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.TaxPosting.Dtos;
using ERP.SharedKernel.Context;
using MediatR;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;
using TaxPostingCalculationService = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingCalculationService;

namespace ERP.Modules.Finance.Application.TaxPosting.Queries.PreviewTaxPosting;

/// <summary>Read-only calculation preview - no persistence, no Voucher. Resolves the Tax Rate from the Tax
/// module (never re-implements the rate lookup), computes the Tax Amount and the Skip/Post outcome, and
/// reports whether the source transaction is already Posted (Idempotency, surfaced before an actual Post
/// attempt so a retried request gets a clean answer instead of a raw conflict).</summary>
public sealed record PreviewTaxPostingQuery(
    TaxDirection Direction, string SourceReferenceType, Guid SourceReferenceId, Guid? TaxProfileId, decimal TaxableAmount,
    Guid? CurrencyId, Guid FiscalPeriodId, DateOnly PostingDate) : IQuery<TaxPostingPreviewDto>;

public sealed class PreviewTaxPostingQueryHandler(
    ITaxProfileService taxProfileService, ITaxAccountMappingRepository mappingRepository, ITaxPostingRepository postingRepository,
    ICurrentUserContext currentUser) : IRequestHandler<PreviewTaxPostingQuery, TaxPostingPreviewDto>
{
    public async Task<TaxPostingPreviewDto> Handle(PreviewTaxPostingQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to preview a Tax Posting.");

        var expectedIdempotencyKey = TaxPostingAggregate.BuildIdempotencyKey(request.SourceReferenceType, request.SourceReferenceId);
        var alreadyPosted = await postingRepository.GetPostedByIdempotencyKeyAsync(companyId, expectedIdempotencyKey, cancellationToken) is not null;

        var rate = request.TaxProfileId is null
            ? 0m
            : await taxProfileService.GetRateAsOfAsync(request.TaxProfileId.Value, request.PostingDate, cancellationToken) ?? 0m;

        if (TaxPostingCalculationService.IsExempt(request.TaxProfileId, request.TaxableAmount, rate))
        {
            var exemptReason = request.TaxProfileId is null
                ? "No Tax Profile - the source transaction is exempt."
                : rate <= 0m
                    ? "The resolved Tax Rate is zero as of the Posting Date."
                    : "The Taxable Amount is zero or negative.";

            return new TaxPostingPreviewDto(
                IsExempt: true, exemptReason, request.TaxProfileId, rate, request.TaxableAmount, 0m, null, expectedIdempotencyKey, alreadyPosted);
        }

        var taxAmount = TaxPostingCalculationService.ComputeTaxAmount(request.TaxableAmount, rate);

        var mapping = await mappingRepository.GetActiveAsync(companyId, request.TaxProfileId!.Value, request.Direction, cancellationToken);

        return new TaxPostingPreviewDto(
            IsExempt: false,
            ExemptReason: null,
            request.TaxProfileId,
            rate,
            request.TaxableAmount,
            taxAmount,
            mapping?.AccountId,
            expectedIdempotencyKey,
            alreadyPosted);
    }
}
