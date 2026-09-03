using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxSettlementStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlementStatus;

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.SettleTaxSettlement;

/// <summary>Posts a Draft Tax Settlement's own single consolidated Voucher through TaxPostingPostingService
/// exclusively - never a second posting engine.</summary>
public sealed record SettleTaxSettlementCommand(Guid TaxSettlementId) : ICommand, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxSettlement";
    public string Action => "Settle";
    public string? EntityId => TaxSettlementId.ToString();
}

public sealed class SettleTaxSettlementCommandValidator : AbstractValidator<SettleTaxSettlementCommand>
{
    public SettleTaxSettlementCommandValidator() => RuleFor(x => x.TaxSettlementId).NotEmpty();
}

public sealed class SettleTaxSettlementCommandHandler(
    ITaxSettlementRepository settlementRepository, ITaxAccountMappingRepository mappingRepository, IFiscalYearRepository fiscalYearRepository,
    TaxPostingPostingService postingService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<SettleTaxSettlementCommand>
{
    public async Task Handle(SettleTaxSettlementCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to settle a Tax Settlement.");

        var settlement = await settlementRepository.GetByIdAsync(request.TaxSettlementId, cancellationToken)
            ?? throw new EntityNotFoundException("TaxSettlement", request.TaxSettlementId);
        settlement.EnsureBelongsToCompany(companyId);

        if (settlement.Status != TaxSettlementStatus.Draft)
        {
            throw new BusinessRuleViolationException("TAX_SETTLEMENT_INVALID_TRANSITION", "Only a Draft Tax Settlement can be Settled.");
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, settlement.FiscalPeriodId, cancellationToken);

        var inputTaxAccountId = Guid.Empty;
        if (settlement.TotalInputTax > 0m)
        {
            var inputMapping = await mappingRepository.GetActiveAsync(companyId, settlement.TaxProfileId, TaxDirection.Input, cancellationToken)
                ?? throw new BusinessRuleViolationException(
                    "TAX_ACCOUNT_MAPPING_NOT_CONFIGURED", "No active Input Tax Account Mapping is configured for this Tax Profile.");
            inputTaxAccountId = inputMapping.AccountId;
        }

        var outputTaxAccountId = Guid.Empty;
        if (settlement.TotalOutputTax > 0m)
        {
            var outputMapping = await mappingRepository.GetActiveAsync(companyId, settlement.TaxProfileId, TaxDirection.Output, cancellationToken)
                ?? throw new BusinessRuleViolationException(
                    "TAX_ACCOUNT_MAPPING_NOT_CONFIGURED", "No active Output Tax Account Mapping is configured for this Tax Profile.");
            outputTaxAccountId = outputMapping.AccountId;
        }

        var voucherId = await postingService.SettleAsync(
            settlement.SettlementNumber, settlement.SettlementDate, settlement.FiscalPeriodId, $"Tax Settlement {settlement.SettlementNumber}",
            inputTaxAccountId, outputTaxAccountId, settlement.TotalInputTax, settlement.TotalOutputTax, settlement.ClearingAccountId,
            currentUser.UserId, cancellationToken);

        settlement.Settle(voucherId, currentUser.UserId);
        settlementRepository.Update(settlement);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
