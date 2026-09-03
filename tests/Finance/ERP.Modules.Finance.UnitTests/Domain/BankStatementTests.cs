using ERP.Modules.Finance.Domain.Bank;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.UnitTests.Domain;

public class BankStatementTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid BankAccountId = Guid.NewGuid();
    private static readonly DateOnly PeriodStart = new(2026, 1, 1);
    private static readonly DateOnly PeriodEnd = new(2026, 1, 31);

    private static BankStatement CreateStatement(string hash = "HASH1") =>
        BankStatement.Create(
            TenantId, CompanyId, BankAccountId, PeriodEnd, PeriodStart, PeriodEnd, 0m, 100m, hash, "statement.csv", ActorId);

    [Fact]
    public void Create_Should_Throw_When_AccountMissing()
    {
        var act = () => BankStatement.Create(
            TenantId, CompanyId, Guid.Empty, PeriodEnd, PeriodStart, PeriodEnd, 0m, 100m, "HASH1", "statement.csv", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_STATEMENT_ACCOUNT_REQUIRED");
    }

    [Fact]
    public void Create_Should_Throw_When_PeriodEndBeforeStart()
    {
        var act = () => BankStatement.Create(
            TenantId, CompanyId, BankAccountId, PeriodEnd, PeriodEnd, PeriodStart, 0m, 100m, "HASH1", "statement.csv", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_STATEMENT_PERIOD_INVALID");
    }

    [Fact]
    public void Create_Should_Succeed_With_ImportedStatus()
    {
        var statement = CreateStatement();

        statement.Status.Should().Be(BankStatementStatus.Imported);
        statement.Lines.Should().BeEmpty();
    }

    [Fact]
    public void AddLine_Should_Throw_When_DescriptionMissing()
    {
        var statement = CreateStatement();

        var act = () => statement.AddLine(PeriodStart, "  ", 100m, null);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_STATEMENT_LINE_DESCRIPTION_REQUIRED");
    }

    [Fact]
    public void AddLine_Should_Throw_When_AmountZero()
    {
        var statement = CreateStatement();

        var act = () => statement.AddLine(PeriodStart, "Deposit", 0m, null);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "BANK_STATEMENT_LINE_AMOUNT_INVALID");
    }

    [Fact]
    public void AddLine_Should_AppendLine_And_ComputeLineHash()
    {
        var statement = CreateStatement();

        var line = statement.AddLine(PeriodStart, "Deposit", 100m, "REF1");

        statement.Lines.Should().ContainSingle();
        line.BankAccountId.Should().Be(BankAccountId);
        line.LineHash.Should().Be(BankStatementLine.ComputeLineHash(BankAccountId, PeriodStart, 100m, "REF1", "Deposit"));
        line.MatchStatus.Should().Be(BankStatementLineMatchStatus.Unmatched);
    }

    [Fact]
    public void ComputeImportSourceHash_Should_BeDeterministic_ForSameInputs()
    {
        var fileBytes = "Date,Description,Amount,Reference\n2026-01-05,Deposit,100.00,REF1\n"u8.ToArray();

        var hash1 = BankStatement.ComputeImportSourceHash(BankAccountId, PeriodStart, PeriodEnd, fileBytes);
        var hash2 = BankStatement.ComputeImportSourceHash(BankAccountId, PeriodStart, PeriodEnd, fileBytes);

        hash1.Should().Be(hash2);
    }

    [Fact]
    public void ComputeImportSourceHash_Should_Differ_When_FileBytesDiffer()
    {
        var fileBytesA = "A"u8.ToArray();
        var fileBytesB = "B"u8.ToArray();

        var hashA = BankStatement.ComputeImportSourceHash(BankAccountId, PeriodStart, PeriodEnd, fileBytesA);
        var hashB = BankStatement.ComputeImportSourceHash(BankAccountId, PeriodStart, PeriodEnd, fileBytesB);

        hashA.Should().NotBe(hashB);
    }

    [Fact]
    public void ComputeLineHash_Should_BeDeterministic_ForSameInputs()
    {
        var hash1 = BankStatementLine.ComputeLineHash(BankAccountId, PeriodStart, 100m, "REF1", "Deposit");
        var hash2 = BankStatementLine.ComputeLineHash(BankAccountId, PeriodStart, 100m, "REF1", "Deposit");

        hash1.Should().Be(hash2);
    }

    [Fact]
    public void ComputeLineHash_Should_Differ_When_AmountDiffers()
    {
        var hash1 = BankStatementLine.ComputeLineHash(BankAccountId, PeriodStart, 100m, "REF1", "Deposit");
        var hash2 = BankStatementLine.ComputeLineHash(BankAccountId, PeriodStart, 200m, "REF1", "Deposit");

        hash1.Should().NotBe(hash2);
    }

    [Fact]
    public void MarkLineMatched_Should_SetMatchStatus_And_MatchedTransactionId()
    {
        var statement = CreateStatement();
        var line = statement.AddLine(PeriodStart, "Deposit", 100m, "REF1");
        var transactionId = Guid.NewGuid();

        statement.MarkLineMatched(line.Id, transactionId);

        line.MatchStatus.Should().Be(BankStatementLineMatchStatus.Matched);
        line.MatchedBankTransactionId.Should().Be(transactionId);
    }

    [Fact]
    public void MarkLineAdjusted_Should_SetMatchStatus_And_MatchedTransactionId()
    {
        var statement = CreateStatement();
        var line = statement.AddLine(PeriodStart, "Bank Fee", -10m, null);
        var transactionId = Guid.NewGuid();

        statement.MarkLineAdjusted(line.Id, transactionId);

        line.MatchStatus.Should().Be(BankStatementLineMatchStatus.Adjusted);
        line.MatchedBankTransactionId.Should().Be(transactionId);
    }
}
