using ERP.Modules.Finance.Application.FiscalYears.Commands.CloseFiscalPeriod;
using ERP.Modules.Finance.Application.TaxPosting.Commands.PostTaxPosting;
using ERP.Modules.Finance.Application.TaxPosting.Services;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using IFiscalYearRepository = global::ERP.Modules.Finance.Domain.FiscalYears.IFiscalYearRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingSourceTypes = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingSourceTypes;

namespace ERP.Modules.Finance.IntegrationTests.TaxPosting;

/// <summary>Idempotency, closed-period, and company-isolation guard tests for the Tax Posting pipeline -
/// mirrors RevaluationRunGuardTests exactly.</summary>
public class TaxPostingGuardTests : TaxPostingIntegrationTestBase
{
    [Fact]
    public async Task Post_Should_Throw_When_FiscalPeriodClosed()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var fiscalYearRepository = scope.ServiceProvider.GetRequiredService<IFiscalYearRepository>();
        var fiscalYear = await fiscalYearRepository.GetByFiscalPeriodIdAsync(CompanyId, fixture.FirstPeriodId);
        await sender.Send(new CloseFiscalPeriodCommand(fiscalYear!.Id, fixture.FirstPeriodId));

        var act = async () => await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, Guid.NewGuid(), TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "FISCAL_PERIOD_NOT_OPEN");
    }

    [Fact]
    public async Task GetById_Should_Throw_NotFound_When_PostingBelongsToAnotherCompany()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var postingId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, Guid.NewGuid(), TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));

        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var posting = await postingRepository.GetByIdAsync(postingId);

        // Risk: a caller in a different Company must never even learn the Tax Posting exists - the mismatch
        // surfaces as EntityNotFoundException, never a 403 (no IDOR).
        var act = () => posting!.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public async Task Post_Should_Throw_When_TaxAccountMappingNotConfigured()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var unmappedTaxProfileId = Guid.NewGuid();
        TaxProfileServiceMock
            .Setup(x => x.GetRateAsOfAsync(unmappedTaxProfileId, It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(10m);

        var act = async () => await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, Guid.NewGuid(), unmappedTaxProfileId, 720m, fixture.ExpenseAccountId,
            null, fixture.FirstPeriodId, PostingDate, null));

        (await act.Should().ThrowAsync<BusinessRuleViolationException>()).Where(e => e.ErrorCode == "TAX_ACCOUNT_MAPPING_NOT_CONFIGURED");
    }

    [Fact]
    public async Task ConcurrentPost_ForSameSourceTransaction_Should_NeverDoublePost()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var sourceId = Guid.NewGuid();

        // Two concurrent Post attempts for the identical source transaction, both racing past the
        // Application-layer idempotency pre-check - the database's own filtered unique index on
        // (CompanyId, PostedIdempotencyKey) is the real backstop.
        var task1 = sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, sourceId, TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));
        var task2 = sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, sourceId, TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));

        try
        {
            await Task.WhenAll(task1, task2);
        }
        catch
        {
            // One side may legitimately fail with a raw constraint violation (documented limitation - see
            // PostTaxPostingCommandHandler) - what matters is that exactly one Posted row/Voucher survives.
        }

        var dbContext = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Infrastructure.Persistence.FinanceDbContext>();
        var postedCount = dbContext.TaxPostings.Count(
            p => p.CompanyId == CompanyId && p.SourceReferenceId == sourceId && p.Status == global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingStatus.Posted);
        postedCount.Should().Be(1, "the same source transaction must never be posted twice even under a concurrent race");
    }
}
