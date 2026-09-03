using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;
using IAccountRepository = global::ERP.Modules.Finance.Domain.Accounts.IAccountRepository;
using ITaxSettlementNumberGenerator = global::ERP.Modules.Finance.Application.Common.Ports.ITaxSettlementNumberGenerator;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxSettlementAggregate = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlement;

namespace ERP.Modules.Finance.Application.TaxPosting.Commands.CreateTaxSettlement;

/// <summary>Aggregates every still-unsettled Posted Tax Posting for one Fiscal Period/Tax Profile into a Draft
/// Tax Settlement, and marks each included posting as claimed (Business Rule: a Tax Posting can never be
/// double-settled) - mirrors CreateRevaluationRunCommand's own "persist a Draft from an already-computed
/// snapshot" shape.</summary>
public sealed record CreateTaxSettlementCommand(Guid FiscalPeriodId, Guid TaxProfileId, DateOnly SettlementDate, Guid ClearingAccountId)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Finance";
    public string EntityName => "TaxSettlement";
    public string Action => "Create";
    public string? EntityId => null;
}

public sealed class CreateTaxSettlementCommandValidator : AbstractValidator<CreateTaxSettlementCommand>
{
    public CreateTaxSettlementCommandValidator()
    {
        RuleFor(x => x.FiscalPeriodId).NotEmpty();
        RuleFor(x => x.TaxProfileId).NotEmpty();
        RuleFor(x => x.ClearingAccountId).NotEmpty();
    }
}

public sealed class CreateTaxSettlementCommandHandler(
    ITaxSettlementRepository settlementRepository, ITaxPostingRepository postingRepository, IAccountRepository accountRepository,
    ITaxSettlementNumberGenerator numberGenerator, IUnitOfWork unitOfWork, ICurrentUserContext currentUser)
    : IRequestHandler<CreateTaxSettlementCommand, Guid>
{
    public async Task<Guid> Handle(CreateTaxSettlementCommand request, CancellationToken cancellationToken)
    {
        var companyId = currentUser.RequireCompanyId("A Company context is required to create a Tax Settlement.");

        await TaxAccountValidation.ValidateAccountAsync(accountRepository, companyId, request.ClearingAccountId, cancellationToken);

        var postings = await postingRepository.GetUnsettledPostedAsync(companyId, request.FiscalPeriodId, request.TaxProfileId, cancellationToken);

        var totalInput = postings.Where(p => p.Direction == TaxDirection.Input).Sum(p => p.TaxAmount);
        var totalOutput = postings.Where(p => p.Direction == TaxDirection.Output).Sum(p => p.TaxAmount);

        var settlementNumber = await numberGenerator.NextAsync(companyId, cancellationToken);

        var settlement = TaxSettlementAggregate.Create(
            currentUser.TenantId, companyId, settlementNumber, request.FiscalPeriodId, request.TaxProfileId, request.SettlementDate,
            totalInput, totalOutput, request.ClearingAccountId, postings.Select(p => p.Id).ToList(), currentUser.UserId);

        settlementRepository.Add(settlement);

        foreach (var posting in postings)
        {
            posting.AssignToSettlement(settlement.Id, currentUser.UserId);
            postingRepository.Update(posting);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return settlement.Id;
    }
}
