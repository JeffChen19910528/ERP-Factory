using ERP.Modules.Finance.Domain.Bank;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Bank;

public class BankAccountRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly BankAccountRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid GlAccountId = Guid.NewGuid();
    private static readonly DateOnly OpeningBalanceDate = new(2026, 1, 1);

    public BankAccountRepositoryTests() => _repository = new BankAccountRepository(_factory.Context);

    private static BankAccount CreateAccount(string code = "BANK-001") =>
        BankAccount.Create(
            TenantId, CompanyId, code, "Operating Account", "First National Bank", "Main Branch", "1234567890", "IBAN123", "SWIFTXX",
            GlAccountId, null, 0m, OpeningBalanceDate, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var account = CreateAccount();
        _repository.Add(account);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(account.Id);

        loaded.Should().NotBeNull();
        loaded!.AccountCode.Should().Be("BANK-001");
        loaded.AccountNumber.Should().Be("1234567890");
        loaded.Status.Should().Be(BankAccountStatus.Active);
    }

    [Fact]
    public async Task ExistsWithCodeInCompanyAsync_Should_DetectDuplicates()
    {
        var account = CreateAccount("BANK-DUP");
        _repository.Add(account);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "BANK-DUP")).Should().BeTrue();
        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "BANK-OTHER")).Should().BeFalse();
        (await _repository.ExistsWithCodeInCompanyAsync(CompanyId, "BANK-DUP", account.Id)).Should().BeFalse();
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
        loaded!.Status.Should().Be(BankAccountStatus.Inactive);
    }

    public void Dispose() => _factory.Dispose();
}
