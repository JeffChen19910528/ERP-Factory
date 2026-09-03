using ERP.Modules.Finance.Domain.Accounts;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Accounts;

public class AccountRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly AccountRepository _repository;
    private static readonly DateOnly EffectiveDate = new(2026, 1, 1);

    public AccountRepositoryTests()
    {
        _repository = new AccountRepository(_factory.Context);
    }

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var tenantId = Guid.NewGuid();
        var companyId = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var account = Account.Create(
            tenantId, companyId, "1000", "Cash", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, null, true,
            null, EffectiveDate, "note", actorId);
        _repository.Add(account);
        await _factory.Context.SaveChangesAsync();

        var loaded = await _repository.GetByIdAsync(account.Id);

        loaded.Should().NotBeNull();
        loaded!.AccountCode.Should().Be("1000");
        loaded.AccountGroup.Should().Be(AccountGroup.Asset);
        loaded.IsPostingAllowed.Should().BeTrue();
    }

    [Fact]
    public async Task ExistsWithCodeInCompanyAsync_Should_ScopeUniquenessPerCompany()
    {
        var tenantId = Guid.NewGuid();
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        var account = Account.Create(
            tenantId, companyA, "1000", "Cash", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, null, true,
            null, EffectiveDate, null, actorId);
        _repository.Add(account);
        await _factory.Context.SaveChangesAsync();

        (await _repository.ExistsWithCodeInCompanyAsync(companyA, "1000")).Should().BeTrue();
        (await _repository.ExistsWithCodeInCompanyAsync(companyB, "1000")).Should().BeFalse();
    }

    [Fact]
    public async Task GetAllByCompanyAsync_Should_ReturnOnlyThatCompanysAccounts()
    {
        var tenantId = Guid.NewGuid();
        var companyA = Guid.NewGuid();
        var companyB = Guid.NewGuid();
        var actorId = Guid.NewGuid();

        _repository.Add(Account.Create(
            tenantId, companyA, "1000", "Cash", AccountGroup.Asset, AccountCategory.CurrentAsset, AccountType.Cash, null, null, true,
            null, EffectiveDate, null, actorId));
        _repository.Add(Account.Create(
            tenantId, companyB, "2000", "Accounts Payable", AccountGroup.Liability, AccountCategory.CurrentLiability,
            AccountType.AccountsPayable, null, null, true, null, EffectiveDate, null, actorId));
        await _factory.Context.SaveChangesAsync();

        var companyAAccounts = await _repository.GetAllByCompanyAsync(companyA);

        companyAAccounts.Should().ContainSingle().Which.AccountCode.Should().Be("1000");
    }

    public void Dispose() => _factory.Dispose();
}
