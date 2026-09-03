using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Purchase.Application.Common.Ports;
using ERP.Modules.Purchase.Application.SupplierQuotations.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using SupplierQuotationStatus = global::ERP.Modules.Purchase.Domain.SupplierQuotations.SupplierQuotationStatus;
using IRfqRepository = global::ERP.Modules.Purchase.Domain.Rfqs.IRfqRepository;
using RfqCompanyGuard = global::ERP.Modules.Purchase.Application.Rfqs.Services.RfqCompanyGuard;
using ISupplierQuotationRepository = global::ERP.Modules.Purchase.Domain.SupplierQuotations.ISupplierQuotationRepository;

namespace ERP.Modules.Purchase.Application.SupplierQuotations.Queries.CompareSupplierQuotations;

public sealed record CompareSupplierQuotationsQuery(Guid RfqId, decimal? PriceWeight, decimal? DeliveryLeadTimeWeight) : IQuery<SupplierQuotationComparisonResultDto>;

public sealed record SupplierQuotationComparisonItemDto(
    Guid SupplierQuotationId, Guid SupplierId, string Code, string Status, decimal TotalPrice,
    int DeliveryLeadTimeDays, decimal Score, DateTimeOffset CreatedAt, bool IsRecommended);

public sealed record SupplierQuotationComparisonResultDto(
    Guid RfqId, IReadOnlyCollection<SupplierQuotationComparisonItemDto> Items, Guid? RecommendedSupplierQuotationId, Guid? RecommendedSupplierId);

/// <summary>
/// Read-only comparison across every non-Cancelled Supplier Quotation for one RFQ (BA spec's
/// "Comparison / Scoring" section). Never mutates any Supplier Quotation's own Status - CQRS's "queries
/// never modify state" rule. Delegates scoring to the pluggable ISupplierQuotationScoringPolicy so a future
/// Rule-Engine-backed policy can replace the default without any change here.
/// </summary>
public sealed class CompareSupplierQuotationsQueryHandler(
    IRfqRepository rfqRepository,
    ISupplierQuotationRepository supplierQuotationRepository,
    ITaxProfileService taxProfileService,
    ISupplierQuotationScoringPolicy scoringPolicy,
    ICurrentUserContext currentUser) : IRequestHandler<CompareSupplierQuotationsQuery, SupplierQuotationComparisonResultDto>
{
    public async Task<SupplierQuotationComparisonResultDto> Handle(CompareSupplierQuotationsQuery request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId();

        var rfq = await rfqRepository.GetByIdAsync(request.RfqId, cancellationToken)
            ?? throw new EntityNotFoundException("Rfq", request.RfqId);

        RfqCompanyGuard.EnsureBelongsToCompany(rfq, companyId);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var allQuotations = await supplierQuotationRepository.GetByRfqIdAsync(request.RfqId, cancellationToken);

        var eligible = allQuotations
            .Where(q => q.CompanyId == companyId)
            .Select(q => (Quotation: q, EffectiveStatus: SupplierQuotationEffectiveStatusCalculator.Compute(q.Status, q.ValidUntil, today)))
            .Where(x => x.EffectiveStatus != SupplierQuotationStatus.Cancelled)
            .ToList();

        if (eligible.Count == 0)
        {
            return new SupplierQuotationComparisonResultDto(request.RfqId, [], null, null);
        }

        var totalPrices = new Dictionary<Guid, decimal>();
        foreach (var (quotation, _) in eligible)
        {
            var linesTotal = 0m;
            foreach (var line in quotation.Lines)
            {
                var taxRate = line.TaxProfileId.HasValue
                    ? await taxProfileService.GetRateAsOfAsync(line.TaxProfileId.Value, today, cancellationToken) ?? 0m
                    : 0m;

                linesTotal += line.LineTotal * (1 + taxRate / 100m);
            }

            totalPrices[quotation.Id] = linesTotal * quotation.ExchangeRate;
        }

        var weights = new SupplierQuotationScoringWeights(request.PriceWeight ?? 0.5m, request.DeliveryLeadTimeWeight ?? 0.5m);
        var facts = eligible
            .Select(x => new SupplierQuotationComparisonFact(x.Quotation.Id, totalPrices[x.Quotation.Id], x.Quotation.DeliveryLeadTimeDays))
            .ToArray();
        var scores = scoringPolicy.Score(facts, weights);

        var recommended = eligible
            .Where(x => x.EffectiveStatus != SupplierQuotationStatus.Expired)
            .OrderByDescending(x => scores[x.Quotation.Id])
            .ThenBy(x => x.Quotation.CreatedAt)
            .FirstOrDefault();

        var items = eligible
            .Select(x => new SupplierQuotationComparisonItemDto(
                x.Quotation.Id, x.Quotation.SupplierId, x.Quotation.Code, x.EffectiveStatus.ToString(),
                totalPrices[x.Quotation.Id], x.Quotation.DeliveryLeadTimeDays, scores[x.Quotation.Id],
                x.Quotation.CreatedAt, recommended.Quotation is not null && x.Quotation.Id == recommended.Quotation.Id))
            .ToArray();

        return new SupplierQuotationComparisonResultDto(
            request.RfqId, items, recommended.Quotation?.Id, recommended.Quotation?.SupplierId);
    }
}
