using ERP.Modules.Finance.Application.Accounts.Services;
using ERP.Modules.Finance.Domain.Accounts;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Accounts;

public class AccountCompanyGuardTests
{
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);

    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var account = Account.Create(
            Guid.NewGuid(), Guid.NewGuid(), "1000", "Cash", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null,
            null, true, null, EffectiveDate, null, Guid.NewGuid());

        var act = () => account.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var account = Account.Create(
            Guid.NewGuid(), companyId, "1000", "Cash", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, null,
            true, null, EffectiveDate, null, Guid.NewGuid());

        var act = () => account.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
