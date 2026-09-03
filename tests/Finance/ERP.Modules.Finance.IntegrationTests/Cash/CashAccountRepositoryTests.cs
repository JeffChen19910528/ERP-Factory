using ERP.Modules.Finance.Domain.Cash;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Cash;

public class CashAccountRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly CashAccountRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid GlAccountId = Guid.NewGuid();

    public CashAccountRepositoryTests() => _repository = new CashAccountRepository(_factory.Context);

    private static CashAccount CreateAccount(string code = "CASH-001") =>
        CashAccount.Create(TenantId, CompanyId, code, "Cash Drawer", CashAccountType.Cash, GlAccountId, null, null, 0m, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var account = CreateAccount();
        _repository.Add(account);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(account.Id);

        loaded.Should().NotBeNull();
        loaded!.AccountCode.Should().Be("CASH-001");
        loaded.Status.Should().Be(CashAccountStatus.Active);
    }

    [Fact]
    public async Task ExistsWithCodeInCompanyAsync_Should_DetectDuplicates()
    {
        var account = CreateAccount("CASH-DUP");
        _repository.Add(account);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "CASH-DUP")).Should().BeTrue();
        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "CASH-OTHER")).Should().BeFalse();
        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "CASH-DUP", account.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Update_Should_PersistStatusChange()
    {
        var account = CreateAccount();
        _repository.Add(account);
        await _factory.Context.SaveChangesAsync();

        account.Deactivate(ActorId);
        _repository.Update(account);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(account.Id);
        loaded!.Status.Should().Be(CashAccountStatus.Inactive);
    }

    public void Dispose() => _factory.Dispose();
}
