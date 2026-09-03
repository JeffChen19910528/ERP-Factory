using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Domain.LedgerBalances;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class LedgerBalanceTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid AccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    [Theory]
    [InlineData(AccountGroup.Asset)]
    [InlineData(AccountGroup.Expense)]
    public void ApplyPosting_Should_ComputeClosingBalance_AsOpeningPlusDebitMinusCredit_ForAssetAndExpense(AccountGroup group)
    {
        var balance = LedgerBalance.CreateForFirstTouch(TenantId, CompanyId, AccountId, FiscalPeriodId, 500m, ActorId);

        balance.ApplyPosting(200m, 50m, group, ActorId);

        balance.ClosingBalance.Should().Be(500m + 200m - 50m);
        balance.PeriodDebitTotal.Should().Be(200m);
        balance.PeriodCreditTotal.Should().Be(50m);
    }

    [Theory]
    [InlineData(AccountGroup.Liability)]
    [InlineData(AccountGroup.Equity)]
    [InlineData(AccountGroup.Revenue)]
    public void ApplyPosting_Should_ComputeClosingBalance_AsOpeningPlusCreditMinusDebit_ForLiabilityEquityRevenue(AccountGroup group)
    {
        var balance = LedgerBalance.CreateForFirstTouch(TenantId, CompanyId, AccountId, FiscalPeriodId, 500m, ActorId);

        balance.ApplyPosting(50m, 200m, group, ActorId);

        balance.ClosingBalance.Should().Be(500m + 200m - 50m);
    }

    [Fact]
    public void ApplyPosting_Should_Accumulate_AcrossMultiplePostings()
    {
        var balance = LedgerBalance.CreateForFirstTouch(TenantId, CompanyId, AccountId, FiscalPeriodId, 0m, ActorId);

        balance.ApplyPosting(100m, 0m, AccountGroup.Asset, ActorId);
        balance.ApplyPosting(50m, 30m, AccountGroup.Asset, ActorId);

        balance.PeriodDebitTotal.Should().Be(150m);
        balance.PeriodCreditTotal.Should().Be(30m);
        balance.ClosingBalance.Should().Be(120m);
    }

    [Fact]
    public void CreateForFirstTouch_Should_SetClosingBalanceEqualToOpening()
    {
        var balance = LedgerBalance.CreateForFirstTouch(TenantId, CompanyId, AccountId, FiscalPeriodId, 250m, ActorId);

        balance.OpeningBalance.Should().Be(250m);
        balance.ClosingBalance.Should().Be(250m);
        balance.PeriodDebitTotal.Should().Be(0m);
        balance.PeriodCreditTotal.Should().Be(0m);
    }
}
