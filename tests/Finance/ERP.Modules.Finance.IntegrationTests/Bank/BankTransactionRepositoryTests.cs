using ERP.Modules.Finance.Domain.Bank;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Bank;

public class BankTransactionRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly BankTransactionRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid BankAccountId = Guid.NewGuid();
    private static readonly Guid CounterpartAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 1, 15);

    public BankTransactionRepositoryTests() => _repository = new BankTransactionRepository(_factory.Context);

    private static BankTransaction CreateDeposit(string number = "BT-0001") =>
        BankTransaction.Create(
            TenantId, CompanyId, number, BankAccountId, BankTransactionType.Deposit, 100m, TransactionDate, FiscalPeriodId, "Test",
            CounterpartAccountId, counterpartBankAccountId: null, transferGroupId: null, sourceReferenceType: null, sourceReferenceId: null,
            ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var transaction = CreateDeposit();
        _repository.Add(transaction);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(transaction.Id);

        loaded.Should().NotBeNull();
        loaded!.TransactionNumber.Should().Be("BT-0001");
        loaded.Amount.Should().Be(100m);
        loaded.IsIncrease.Should().BeTrue();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindTransaction()
    {
        var transaction = CreateDeposit();
        transaction.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        transaction.AttachWorkflowInstance(workflowInstanceId, ActorId);
        _repository.Add(transaction);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(transaction.Id);
    }

    [Fact]
    public async Task ExistsWithNumberInCompanyAsync_Should_DetectDuplicates()
    {
        var transaction = CreateDeposit("BT-DUP");
        _repository.Add(transaction);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "BT-DUP")).Should().BeTrue();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "BT-OTHER")).Should().BeFalse();
    }

    [Fact]
    public async Task GetUnreconciledPostedAsync_Should_ReturnOnly_Posted_NotReconciled_WithinDate()
    {
        var posted = CreateDeposit("BT-POSTED");
        posted.Post(Guid.NewGuid(), ActorId);
        var draft = CreateDeposit("BT-DRAFT");
        var futureDated = BankTransaction.Create(
            TenantId, CompanyId, "BT-FUTURE", BankAccountId, BankTransactionType.Deposit, 50m, new DateOnly(2026, 6, 1), FiscalPeriodId,
            "Test", CounterpartAccountId, null, null, null, null, ActorId);
        futureDated.Post(Guid.NewGuid(), ActorId);

        _repository.Add(posted);
        _repository.Add(draft);
        _repository.Add(futureDated);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await _repository.GetUnreconciledPostedAsync(CompanyId, BankAccountId, new DateOnly(2026, 1, 31));

        result.Should().ContainSingle(t => t.TransactionNumber == "BT-POSTED");
    }

    [Fact]
    public async Task HasOpenTransactionsAsync_Should_DetectDraftOrPendingApproval()
    {
        var draft = CreateDeposit("BT-DRAFT2");
        _repository.Add(draft);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.HasOpenTransactionsAsync(CompanyId, BankAccountId)).Should().BeTrue();
    }

    [Fact]
    public async Task GetTransferPairAsync_Should_FindTheOtherSide()
    {
        var transferGroupId = Guid.NewGuid();
        var destinationBankAccountId = Guid.NewGuid();
        var transferOut = BankTransaction.Create(
            TenantId, CompanyId, "TR-OUT", BankAccountId, BankTransactionType.TransferOut, 100m, TransactionDate, FiscalPeriodId, "Test",
            CounterpartAccountId, destinationBankAccountId, transferGroupId, null, null, ActorId);
        var transferIn = BankTransaction.Create(
            TenantId, CompanyId, "TR-IN", destinationBankAccountId, BankTransactionType.TransferIn, 100m, TransactionDate, FiscalPeriodId,
            "Test", CounterpartAccountId, BankAccountId, transferGroupId, null, null, ActorId);

        _repository.Add(transferOut);
        _repository.Add(transferIn);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var pair = await _repository.GetTransferPairAsync(transferGroupId, transferOut.Id);

        pair.Should().NotBeNull();
        pair!.TransactionNumber.Should().Be("TR-IN");
    }

    public void Dispose() => _factory.Dispose();
}
