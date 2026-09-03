using ERP.Modules.Finance.Domain.Cash;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Cash;

public class CashTransactionRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly CashTransactionRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CashAccountId = Guid.NewGuid();
    private static readonly Guid CounterpartAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly TransactionDate = new(2026, 1, 15);

    public CashTransactionRepositoryTests() => _repository = new CashTransactionRepository(_factory.Context);

    private static CashTransaction CreateReceipt(string number = "CR-0001") =>
        CashTransaction.Create(
            TenantId, CompanyId, number, CashAccountId, CashTransactionType.Receipt, 100m, TransactionDate, FiscalPeriodId, "Test",
            CounterpartAccountId, counterpartCashAccountId: null, transferGroupId: null, sourceReferenceType: null, sourceReferenceId: null,
            isIncrease: true, ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip()
    {
        var transaction = CreateReceipt();
        _repository.Add(transaction);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(transaction.Id);

        loaded.Should().NotBeNull();
        loaded!.TransactionNumber.Should().Be("CR-0001");
        loaded.Amount.Should().Be(100m);
        loaded.IsIncrease.Should().BeTrue();
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindTransaction()
    {
        var transaction = CreateReceipt();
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
        var transaction = CreateReceipt("CR-DUP");
        _repository.Add(transaction);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "CR-DUP")).Should().BeTrue();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "CR-OTHER")).Should().BeFalse();
    }

    [Fact]
    public async Task GetUnreconciledPostedAsync_Should_ReturnOnly_Posted_NotReconciled_WithinDate()
    {
        var posted = CreateReceipt("CR-POSTED");
        posted.Post(Guid.NewGuid(), ActorId);
        var draft = CreateReceipt("CR-DRAFT");
        var futureDated = CashTransaction.Create(
            TenantId, CompanyId, "CR-FUTURE", CashAccountId, CashTransactionType.Receipt, 50m, new DateOnly(2026, 6, 1), FiscalPeriodId,
            "Test", CounterpartAccountId, null, null, null, null, true, ActorId);
        futureDated.Post(Guid.NewGuid(), ActorId);

        _repository.Add(posted);
        _repository.Add(draft);
        _repository.Add(futureDated);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await _repository.GetUnreconciledPostedAsync(CompanyId, CashAccountId, new DateOnly(2026, 1, 31));

        result.Should().ContainSingle(t => t.TransactionNumber == "CR-POSTED");
    }

    [Fact]
    public async Task HasOpenTransactionsAsync_Should_DetectDraftOrPendingApproval()
    {
        var draft = CreateReceipt("CR-DRAFT2");
        _repository.Add(draft);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.HasOpenTransactionsAsync(CompanyId, CashAccountId)).Should().BeTrue();
    }

    [Fact]
    public async Task GetTransferPairAsync_Should_FindTheOtherSide()
    {
        var transferGroupId = Guid.NewGuid();
        var destinationCashAccountId = Guid.NewGuid();
        var transferOut = CashTransaction.Create(
            TenantId, CompanyId, "TR-OUT", CashAccountId, CashTransactionType.TransferOut, 100m, TransactionDate, FiscalPeriodId, "Test",
            CounterpartAccountId, destinationCashAccountId, transferGroupId, null, null, false, ActorId);
        var transferIn = CashTransaction.Create(
            TenantId, CompanyId, "TR-IN", destinationCashAccountId, CashTransactionType.TransferIn, 100m, TransactionDate, FiscalPeriodId, "Test",
            CounterpartAccountId, CashAccountId, transferGroupId, null, null, true, ActorId);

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
