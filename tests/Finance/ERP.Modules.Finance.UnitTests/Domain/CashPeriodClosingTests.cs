using ERP.Modules.Finance.Domain.Cash;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class CashPeriodClosingTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CashAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();

    [Fact]
    public void Create_Should_Throw_When_CashAccountMissing()
    {
        var act = () => CashPeriodClosing.Create(TenantId, CompanyId, Guid.Empty, FiscalPeriodId, 0m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CASH_PERIOD_CLOSING_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalPeriodMissing()
    {
        var act = () => CashPeriodClosing.Create(TenantId, CompanyId, CashAccountId, Guid.Empty, 0m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CASH_PERIOD_CLOSING_FISCAL_PERIOD_REQUIRED");
    }

    [Fact]
    public void Create_Should_Succeed_And_StoreClosingBalance()
    {
        var closing = CashPeriodClosing.Create(TenantId, CompanyId, CashAccountId, FiscalPeriodId, 250m, ActorId);

        closing.CashAccountId.Should().Be(CashAccountId);
        closing.FiscalPeriodId.Should().Be(FiscalPeriodId);
        closing.ClosingBalance.Should().Be(250m);
    }
}
