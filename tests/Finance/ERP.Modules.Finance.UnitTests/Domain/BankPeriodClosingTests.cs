using ERP.Modules.Finance.Domain.Bank;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class BankPeriodClosingTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid BankAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();

    [Fact]
    public void Create_Should_Throw_When_BankAccountMissing()
    {
        var act = () => BankPeriodClosing.Create(TenantId, CompanyId, Guid.Empty, FiscalPeriodId, 0m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_PERIOD_CLOSING_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_FiscalPeriodMissing()
    {
        var act = () => BankPeriodClosing.Create(TenantId, CompanyId, BankAccountId, Guid.Empty, 0m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_PERIOD_CLOSING_FISCAL_PERIOD_REQUIRED");
    }

    [Fact]
    public void Create_Should_Succeed_And_StoreClosingBalance()
    {
        var closing = BankPeriodClosing.Create(TenantId, CompanyId, BankAccountId, FiscalPeriodId, 250m, ActorId);

        closing.BankAccountId.Should().Be(BankAccountId);
        closing.FiscalPeriodId.Should().Be(FiscalPeriodId);
        closing.ClosingBalance.Should().Be(250m);
    }
}
