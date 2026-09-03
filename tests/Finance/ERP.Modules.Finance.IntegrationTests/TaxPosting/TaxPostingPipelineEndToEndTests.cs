using ERP.Modules.Finance.Application.TaxPosting.Commands.AdjustTaxPosting;
using ERP.Modules.Finance.Application.TaxPosting.Commands.CreateTaxSettlement;
using ERP.Modules.Finance.Application.TaxPosting.Commands.PostTaxPosting;
using ERP.Modules.Finance.Application.TaxPosting.Commands.ReverseTaxPosting;
using ERP.Modules.Finance.Application.TaxPosting.Commands.SettleTaxSettlement;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using ITaxPostingRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxPostingRepository;
using ITaxSettlementRepository = global::ERP.Modules.Finance.Domain.TaxPosting.ITaxSettlementRepository;
using IVoucherRepository = global::ERP.Modules.Finance.Domain.Vouchers.IVoucherRepository;
using TaxDirection = global::ERP.Modules.Finance.Domain.TaxPosting.TaxDirection;
using TaxPostingSourceTypes = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingSourceTypes;
using TaxPostingStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxPostingStatus;
using TaxSettlementStatus = global::ERP.Modules.Finance.Domain.TaxPosting.TaxSettlementStatus;

namespace ERP.Modules.Finance.IntegrationTests.TaxPosting;

/// <summary>
/// End-to-end pipeline tests for Tax Posting - Post/Adjust/Reverse/Settle, all exercised through the real
/// Voucher/Journal/General Ledger pipeline (never a mocked posting), verifying total Debit == total Credit and
/// correct account routing throughout (Accounting Verification).
/// </summary>
public class TaxPostingPipelineEndToEndTests : TaxPostingIntegrationTestBase
{
    [Fact]
    public async Task Post_InputTax_Should_DebitTaxAccount_And_CreditExpenseAccount_Balanced()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var sourceId = Guid.NewGuid();
        var postingId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, sourceId, TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, "Input Tax test"));

        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var posting = await postingRepository.GetByIdAsync(postingId);

        posting!.Status.Should().Be(TaxPostingStatus.Posted);
        posting.TaxAmount.Should().Be(72m);
        posting.TaxAccountId.Should().Be(fixture.InputTaxAccountId);
        posting.VoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(posting.VoucherId!.Value);

        voucher!.TotalDebit.Should().Be(voucher.TotalCredit, "every Voucher must stay balanced");
        voucher.TotalDebit.Should().Be(72m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.InputTaxAccountId && l.DebitAmount == 72m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.ExpenseAccountId && l.CreditAmount == 72m);
    }

    [Fact]
    public async Task Post_OutputTax_Should_CreditTaxAccount_And_DebitRevenueAccount_Balanced()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var sourceId = Guid.NewGuid();
        var postingId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Output, TaxPostingSourceTypes.CustomerInvoice, sourceId, TaxProfileId, 500m, fixture.RevenueAccountId, null,
            fixture.FirstPeriodId, PostingDate, "Output Tax test"));

        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var posting = await postingRepository.GetByIdAsync(postingId);
        posting!.TaxAmount.Should().Be(50m);
        posting.TaxAccountId.Should().Be(fixture.OutputTaxAccountId);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(posting.VoucherId!.Value);

        voucher!.TotalDebit.Should().Be(voucher.TotalCredit);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.OutputTaxAccountId && l.CreditAmount == 50m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.RevenueAccountId && l.DebitAmount == 50m);
    }

    [Fact]
    public async Task Post_Should_Skip_When_NoTaxProfile_Exempt()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var postingId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, Guid.NewGuid(), null, 100m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));

        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var posting = await postingRepository.GetByIdAsync(postingId);

        posting!.Status.Should().Be(TaxPostingStatus.Skipped);
        posting.VoucherId.Should().BeNull();
        posting.TaxAmount.Should().Be(0m);
    }

    [Fact]
    public async Task Post_CalledTwice_ForSameSourceTransaction_Should_BeIdempotent()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);
        var sourceId = Guid.NewGuid();

        var firstId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, sourceId, TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));
        var secondId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, sourceId, TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));

        secondId.Should().Be(firstId, "the same source transaction must never generate duplicate tax postings");

        var dbContext = scope.ServiceProvider.GetRequiredService<ERP.Modules.Finance.Infrastructure.Persistence.FinanceDbContext>();
        var postingCount = dbContext.TaxPostings.Count(p => p.CompanyId == CompanyId && p.SourceReferenceId == sourceId);
        postingCount.Should().Be(1);
    }

    [Fact]
    public async Task Adjust_Should_CreateLinkedPosting_And_StayBalanced()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var originalId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, Guid.NewGuid(), TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));

        var adjustmentId = await sender.Send(new AdjustTaxPostingCommand(
            originalId, Guid.NewGuid(), 10m, fixture.ExpenseAccountId, fixture.FirstPeriodId, PostingDate, "Rate correction"));

        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var adjustment = await postingRepository.GetByIdAsync(adjustmentId);

        adjustment!.Status.Should().Be(TaxPostingStatus.Posted);
        adjustment.AdjustmentOfTaxPostingId.Should().Be(originalId);
        adjustment.AdjustmentReason.Should().Be("Rate correction");
        adjustment.SourceReferenceType.Should().Be(TaxPostingSourceTypes.TaxAdjustment);

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(adjustment.VoucherId!.Value);
        voucher!.TotalDebit.Should().Be(voucher.TotalCredit);
    }

    [Fact]
    public async Task Reverse_Should_ReverseVoucher_And_ClearIdempotencyKey()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var postingId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, Guid.NewGuid(), TaxProfileId, 720m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null));

        await sender.Send(new ReverseTaxPostingCommand(postingId, "Incorrect Tax Profile", PostingDate));

        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var posting = await postingRepository.GetByIdAsync(postingId);

        posting!.Status.Should().Be(TaxPostingStatus.Reversed);
        posting.PostedIdempotencyKey.Should().BeNull();
        posting.ReversalVoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var reversalVoucher = await voucherRepository.GetByIdAsync(posting.ReversalVoucherId!.Value);
        reversalVoucher!.TotalDebit.Should().Be(reversalVoucher.TotalCredit);
    }

    [Fact]
    public async Task Settlement_Should_ClearAccumulatedTax_Into_ClearingAccount_Balanced()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var fixture = await SetupAsync(sender);

        var inputPostingId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Input, TaxPostingSourceTypes.SupplierInvoice, Guid.NewGuid(), TaxProfileId, 200m, fixture.ExpenseAccountId, null,
            fixture.FirstPeriodId, PostingDate, null)); // 20 Input Tax
        var outputPostingId = await sender.Send(new PostTaxPostingCommand(
            TaxDirection.Output, TaxPostingSourceTypes.CustomerInvoice, Guid.NewGuid(), TaxProfileId, 500m, fixture.RevenueAccountId, null,
            fixture.FirstPeriodId, PostingDate, null)); // 50 Output Tax

        var settlementId = await sender.Send(
            new CreateTaxSettlementCommand(fixture.FirstPeriodId, TaxProfileId, PostingDate, fixture.ClearingAccountId));

        var settlementRepository = scope.ServiceProvider.GetRequiredService<ITaxSettlementRepository>();
        var settlement = await settlementRepository.GetByIdAsync(settlementId);
        settlement!.TotalInputTax.Should().Be(20m);
        settlement.TotalOutputTax.Should().Be(50m);
        settlement.NetAmount.Should().Be(30m);

        await sender.Send(new SettleTaxSettlementCommand(settlementId));

        settlement = await settlementRepository.GetByIdAsync(settlementId);
        settlement!.Status.Should().Be(TaxSettlementStatus.Settled);
        settlement.VoucherId.Should().NotBeNull();

        var voucherRepository = scope.ServiceProvider.GetRequiredService<IVoucherRepository>();
        var voucher = await voucherRepository.GetByIdAsync(settlement.VoucherId!.Value);
        voucher!.TotalDebit.Should().Be(voucher.TotalCredit);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.InputTaxAccountId && l.CreditAmount == 20m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.OutputTaxAccountId && l.DebitAmount == 50m);
        voucher.Lines.Should().Contain(l => l.AccountId == fixture.ClearingAccountId && l.CreditAmount == 30m);

        var postingRepository = scope.ServiceProvider.GetRequiredService<ITaxPostingRepository>();
        var inputPosting = await postingRepository.GetByIdAsync(inputPostingId);
        var outputPosting = await postingRepository.GetByIdAsync(outputPostingId);
        inputPosting!.TaxSettlementId.Should().Be(settlementId);
        outputPosting!.TaxSettlementId.Should().Be(settlementId);
    }
}
