using ERP.Modules.Finance.Domain.Cash;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class CashReconciliationTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CashAccountId = Guid.NewGuid();
    private static readonly DateOnly StatementDate = new(2026, 1, 31);

    private static CashReconciliation CreateReconciliation(
        decimal openingBalance, decimal statementBalance, IReadOnlyCollection<(Guid, decimal)> candidates) =>
        CashReconciliation.Create(TenantId, CompanyId, CashAccountId, StatementDate, openingBalance, statementBalance, candidates, ActorId);

    [Fact]
    public void Create_Should_Throw_When_CashAccountMissing()
    {
        var act = () => CashReconciliation.Create(TenantId, CompanyId, Guid.Empty, StatementDate, 0m, 0m, [], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CASH_RECONCILIATION_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_BuildOneUnclearedLine_PerCandidate()
    {
        var transactionId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(0m, 100m, [(transactionId, 100m)]);

        reconciliation.Lines.Should().ContainSingle(l => l.CashTransactionId == transactionId && !l.Cleared);
        reconciliation.Status.Should().Be(ReconciliationStatus.Draft);
    }

    [Fact]
    public void ToggleLine_Should_FlipCleared()
    {
        var transactionId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(0m, 100m, [(transactionId, 100m)]);

        reconciliation.ToggleLine(transactionId, ActorId);

        reconciliation.Lines.Single().Cleared.Should().BeTrue();
    }

    [Fact]
    public void ToggleLine_Should_Throw_When_LineNotFound()
    {
        var reconciliation = CreateReconciliation(0m, 100m, []);

        var act = () => reconciliation.ToggleLine(Guid.NewGuid(), ActorId);

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void ClearedBalance_Should_Sum_OpeningBalance_And_ClearedLinesOnly()
    {
        var clearedId = Guid.NewGuid();
        var unclearedId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(50m, 150m, [(clearedId, 100m), (unclearedId, -30m)]);
        reconciliation.ToggleLine(clearedId, ActorId);

        reconciliation.ClearedBalance.Should().Be(150m);
    }

    [Fact]
    public void Complete_Should_Throw_When_NotBalanced()
    {
        var reconciliation = CreateReconciliation(0m, 999m, []);

        var act = () => reconciliation.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_RECONCILIATION_NOT_BALANCED");
    }

    [Fact]
    public void Complete_Should_TransitionToCompleted_When_ClearedBalanceMatchesStatementBalance()
    {
        var transactionId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(0m, 100m, [(transactionId, 100m)]);
        reconciliation.ToggleLine(transactionId, ActorId);

        reconciliation.Complete(ActorId);

        reconciliation.Status.Should().Be(ReconciliationStatus.Completed);
    }

    [Fact]
    public void Complete_Should_Throw_When_AlreadyCompleted()
    {
        var transactionId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(0m, 100m, [(transactionId, 100m)]);
        reconciliation.ToggleLine(transactionId, ActorId);
        reconciliation.Complete(ActorId);

        var act = () => reconciliation.Complete(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_RECONCILIATION_INVALID_TRANSITION");
    }

    [Fact]
    public void ClearedTransactionIds_Should_ReturnOnlyClearedLines()
    {
        var clearedId = Guid.NewGuid();
        var unclearedId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(0m, 100m, [(clearedId, 100m), (unclearedId, 50m)]);
        reconciliation.ToggleLine(clearedId, ActorId);

        reconciliation.ClearedTransactionIds().Should().ContainSingle().Which.Should().Be(clearedId);
    }

    [Fact]
    public void ToggleLine_Should_Throw_When_AlreadyCompleted()
    {
        var transactionId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(0m, 100m, [(transactionId, 100m)]);
        reconciliation.ToggleLine(transactionId, ActorId);
        reconciliation.Complete(ActorId);

        var act = () => reconciliation.ToggleLine(transactionId, ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CASH_RECONCILIATION_INVALID_TRANSITION");
    }
}
