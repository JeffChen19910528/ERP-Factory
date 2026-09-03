using ERP.Modules.Finance.Domain.Bank;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class BankReconciliationTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid BankAccountId = Guid.NewGuid();
    private static readonly Guid StatementId = Guid.NewGuid();
    private static readonly DateOnly LineDate = new(2026, 1, 15);

    private static BankReconciliation CreateReconciliation(
        decimal openingBalance, decimal statementBalance, IReadOnlyCollection<BankStatementLineMatchCandidate> statementLines,
        IReadOnlyCollection<BankTransactionMatchCandidate> candidateTransactions) =>
        BankReconciliation.Create(
            TenantId, CompanyId, BankAccountId, StatementId, openingBalance, statementBalance, statementLines, candidateTransactions, ActorId);

    [Fact]
    public void Create_Should_Throw_When_BankAccountMissing()
    {
        var act = () => BankReconciliation.Create(TenantId, CompanyId, Guid.Empty, StatementId, 0m, 0m, [], [], ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_RECONCILIATION_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_AutoMatch_When_ExactAmountDateAndReferenceAgree()
    {
        var statementLineId = Guid.NewGuid();
        var transactionId = Guid.NewGuid();

        var statementLines = new[] { new BankStatementLineMatchCandidate(statementLineId, LineDate, 100m, "TXN-1") };
        var candidates = new[] { new BankTransactionMatchCandidate(transactionId, LineDate, 100m, "TXN-1") };

        var reconciliation = CreateReconciliation(0m, 100m, statementLines, candidates);

        var line = reconciliation.Lines.Should().ContainSingle().Which;
        line.BankTransactionId.Should().Be(transactionId);
        line.MatchType.Should().Be(BankReconciliationLineMatchType.Auto);
        line.Cleared.Should().BeTrue();
    }

    [Fact]
    public void Create_Should_AutoMatch_ByUniqueAmountAndDate_When_NoReferenceGiven()
    {
        var statementLineId = Guid.NewGuid();
        var transactionId = Guid.NewGuid();

        var statementLines = new[] { new BankStatementLineMatchCandidate(statementLineId, LineDate, 100m, null) };
        var candidates = new[] { new BankTransactionMatchCandidate(transactionId, LineDate, 100m, "TXN-1") };

        var reconciliation = CreateReconciliation(0m, 100m, statementLines, candidates);

        reconciliation.Lines.Single().BankTransactionId.Should().Be(transactionId);
    }

    [Fact]
    public void Create_Should_LeaveUnmatched_When_AmbiguousMultipleCandidates()
    {
        var statementLineId = Guid.NewGuid();

        var statementLines = new[] { new BankStatementLineMatchCandidate(statementLineId, LineDate, 100m, null) };
        var candidates = new[]
        {
            new BankTransactionMatchCandidate(Guid.NewGuid(), LineDate, 100m, "TXN-1"),
            new BankTransactionMatchCandidate(Guid.NewGuid(), LineDate, 100m, "TXN-2")
        };

        var reconciliation = CreateReconciliation(0m, 100m, statementLines, candidates);

        var line = reconciliation.Lines.Should().ContainSingle().Which;
        line.BankTransactionId.Should().BeNull();
        line.Cleared.Should().BeFalse();
    }

    [Fact]
    public void Create_Should_LeaveUnmatched_When_NoCandidateWithinDateTolerance()
    {
        var statementLineId = Guid.NewGuid();

        var statementLines = new[] { new BankStatementLineMatchCandidate(statementLineId, LineDate, 100m, null) };
        var candidates = new[] { new BankTransactionMatchCandidate(Guid.NewGuid(), LineDate.AddDays(10), 100m, "TXN-1") };

        var reconciliation = CreateReconciliation(0m, 100m, statementLines, candidates);

        reconciliation.Lines.Single().BankTransactionId.Should().BeNull();
    }

    [Fact]
    public void MatchLine_Should_PairStatementLine_To_BankTransaction()
    {
        var statementLineId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(
            0m, 100m, [new BankStatementLineMatchCandidate(statementLineId, LineDate, 100m, null)], []);
        var transactionId = Guid.NewGuid();

        reconciliation.MatchLine(statementLineId, transactionId, ActorId);

        var line = reconciliation.Lines.Single();
        line.BankTransactionId.Should().Be(transactionId);
        line.MatchType.Should().Be(BankReconciliationLineMatchType.Manual);
        line.Cleared.Should().BeTrue();
    }

    [Fact]
    public void MatchLine_Should_Throw_When_LineAlreadyMatched()
    {
        var statementLineId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(
            0m, 100m, [new BankStatementLineMatchCandidate(statementLineId, LineDate, 100m, null)], []);
        reconciliation.MatchLine(statementLineId, Guid.NewGuid(), ActorId);

        var act = () => reconciliation.MatchLine(statementLineId, Guid.NewGuid(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_RECONCILIATION_LINE_ALREADY_MATCHED");
    }

    [Fact]
    public void AttachAdjustment_Should_PairStatementLine_And_SetAdjustmentMatchType()
    {
        var statementLineId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(
            0m, -10m, [new BankStatementLineMatchCandidate(statementLineId, LineDate, -10m, null)], []);
        var transactionId = Guid.NewGuid();

        reconciliation.AttachAdjustment(statementLineId, transactionId, ActorId);

        var line = reconciliation.Lines.Single();
        line.MatchType.Should().Be(BankReconciliationLineMatchType.Adjustment);
        line.Cleared.Should().BeTrue();
    }

    [Fact]
    public void Complete_Should_Throw_When_NotBalanced()
    {
        var reconciliation = CreateReconciliation(0m, 999m, [], []);

        var act = () => reconciliation.Complete(new Dictionary<Guid, decimal>(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_RECONCILIATION_NOT_BALANCED");
    }

    [Fact]
    public void Complete_Should_TransitionToCompleted_When_ClearedBalanceMatchesStatementBalance()
    {
        var statementLineId = Guid.NewGuid();
        var transactionId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(
            0m, 100m, [new BankStatementLineMatchCandidate(statementLineId, LineDate, 100m, "TXN-1")],
            [new BankTransactionMatchCandidate(transactionId, LineDate, 100m, "TXN-1")]);

        reconciliation.Complete(new Dictionary<Guid, decimal> { [transactionId] = 100m }, ActorId);

        reconciliation.Status.Should().Be(BankReconciliationStatus.Completed);
    }

    [Fact]
    public void Complete_Should_Throw_When_AlreadyCompleted()
    {
        var reconciliation = CreateReconciliation(0m, 0m, [], []);
        reconciliation.Complete(new Dictionary<Guid, decimal>(), ActorId);

        var act = () => reconciliation.Complete(new Dictionary<Guid, decimal>(), ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "BANK_RECONCILIATION_INVALID_TRANSITION");
    }

    [Fact]
    public void ClearedMatches_Should_ReturnOnlyClearedLines()
    {
        var statementLineId = Guid.NewGuid();
        var reconciliation = CreateReconciliation(
            0m, 100m, [new BankStatementLineMatchCandidate(statementLineId, LineDate, 100m, null)], []);
        var transactionId = Guid.NewGuid();
        reconciliation.MatchLine(statementLineId, transactionId, ActorId);

        reconciliation.ClearedMatches().Should().ContainSingle(m => m.BankTransactionId == transactionId && m.BankStatementLineId == statementLineId);
    }
}
