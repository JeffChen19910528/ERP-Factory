using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.Common.Ports;
using ERP.Modules.Finance.Application.JournalEntries.Services;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using ITaxPostingNumberGenerator = global::ERP.Modules.Finance.Application.Common.Ports.ITaxPostingNumberGenerator;
using ITaxAccountMappingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxAccountMappingRepository;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPosting;
using TaxPostingCalculationService = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingCalculationService;

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.PostTaxPosting;

/// <summary>
/// The single entry point that turns one source transaction into a Tax Posting - resolves the Tax Rate,
/// computes the Tax Amount, and either Posts a real Voucher (through TaxPostingPostingService exclusively) or
/// Skips (Tax Exemption). Idempotent: a retried call for the same (SourceReferenceType, SourceReferenceId)
/// short-circuits to the already-Posted row instead of creating a duplicate - the Application-layer half of
/// the Idempotency guarantee, backed by the database's own filtered unique index as the concurrency backstop
/// (docs/specifications/usecases/finance/TaxPosting.md).
/// </summary>
public sealed record PostTaxPostingCommand(
    TaxDirection Direction, string SourceReferenceType, Guid SourceReferenceId, Guid? TaxProfileId, decimal TaxableAmount,
    Guid ContraAccountId, Guid? CurrencyId, Guid FiscalPeriodId, DateOnly PostingDate, string? Description)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxPosting";
    public string Action => "Post";
    public string? EntityId => null;
}

public sealed class PostTaxPostingCommandValidator : AbstractValidator<PostTaxPostingCommand>
{
    public PostTaxPostingCommandValidator()
    {
        RuleFor(x => x.SourceReferenceType).NotEmpty();
        RuleFor(x => x.SourceReferenceId).NotEmpty();
        RuleFor(x => x.ContraAccountId).NotEmpty();
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.TaxableAmount).GreaterThanOrEqualTo(0m);
    }
}

public sealed class PostTaxPostingCommandHandler(
    ITaxPostingRepository postingRepository, ITaxAccountMappingRepository mappingRepository, ITaxProfileService taxProfileService,
    IAccountRepository accountRepository, IFiscalYearRepository fiscalYearRepository, ITaxPostingNumberGenerator numberGenerator,
    TaxPostingPostingService postingService, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<PostTaxPostingCommand, Guid>
{
    public async Task<Guid> Handle(PostTaxPostingCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to post a Tax Posting.");

        var expectedIdempotencyKey = TaxPostingAggregate.BuildIdempotencyKey(request.SourceReferenceType, request.SourceReferenceId);

        // Idempotency pre-check (Business Rule: the same source transaction must never generate duplicate tax
        // postings) - a clean short-circuit for the ordinary retried-request case. The filtered unique index
        // on (CompanyId, PostedIdempotencyKey) remains the real backstop for the concurrent race this check
        // cannot cover.
        var alreadyPosted = await postingRepository.GetPostedByIdempotencyKeyAsync(companyId, expectedIdempotencyKey, cancellationToken);
        if (alreadyPosted is not null)
        {
            return alreadyPosted.Id;
        }

        await FiscalPeriodResolution.RequireOpenAsync(fiscalYearRepository, companyId, request.FiscalPeriodId, cancellationToken);

        var rate = request.TaxProfileId is null
            ? 0m
            : await taxProfileService.GetRateAsOfAsync(request.TaxProfileId.Value, request.PostingDate, cancellationToken) ?? 0m;

        var isExempt = TaxPostingCalculationService.IsExempt(request.TaxProfileId, request.TaxableAmount, rate);

        var taxAccountId = Guid.Empty;
        var taxAmount = 0m;

        if (!isExempt)
        {
            var mapping = await mappingRepository.GetActiveAsync(companyId, request.TaxProfileId!.Value, request.Direction, cancellationToken)
                ?? throw new BusinessRuleViolationException(
                    "TAX_ACCOUNT_MAPPING_NOT_CONFIGURED",
                    $"No active {request.Direction} Tax Account Mapping is configured for this Tax Profile.");

            await TaxAccountValidation.ValidateAccountAsync(accountRepository, companyId, mapping.AccountId, cancellationToken);
            taxAccountId = mapping.AccountId;
            taxAmount = TaxPostingCalculationService.ComputeTaxAmount(request.TaxableAmount, rate);
        }

        var postingNumber = await numberGenerator.NextAsync(companyId, cancellationToken);

        var posting = TaxPostingAggregate.Create(
            currentUser.TenantId, companyId, postingNumber, request.Direction, request.SourceReferenceType, request.SourceReferenceId,
            request.TaxProfileId, rate, request.TaxableAmount, taxAmount, request.CurrencyId, request.FiscalPeriodId, request.PostingDate,
            taxAccountId, null, null, request.Description, currentUser.UserId);

        postingRepository.Add(posting);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (isExempt)
        {
            posting.Skip("Exempt - no Tax Profile, a zero Tax Rate, or a zero Taxable Amount.", currentUser.UserId);
            postingRepository.Update(posting);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            return posting.Id;
        }

        // Concurrency backstop (Idempotency): the filtered unique index on (CompanyId, PostedIdempotencyKey)
        // is the real database-level guarantee against two concurrent requests for the identical source
        // transaction both posting - the losing request's SaveChangesAsync fails with a raw constraint
        // violation here, mirroring how CreateRevaluationRunCommandHandler relies on the same index without an
        // explicit translated catch (Application has no EF Core reference to type-check a DbUpdateException
        // against - module-boundary-standard.md).
        var voucherId = await postingService.PostAsync(
            postingNumber, request.PostingDate, request.FiscalPeriodId, request.Description ?? $"Tax Posting {postingNumber}",
            request.Direction, taxAccountId, request.ContraAccountId, taxAmount, request.CurrencyId, currentUser.UserId, cancellationToken);

        posting.Post(voucherId, currentUser.UserId);
        postingRepository.Update(posting);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return posting.Id;
    }
}
