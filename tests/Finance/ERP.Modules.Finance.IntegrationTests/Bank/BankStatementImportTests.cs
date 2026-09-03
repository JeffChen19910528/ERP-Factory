using System.Text;
using ERP.Modules.Finance.Application.Bank.Commands.CreateBankAccount;
using ERP.Modules.Finance.Application.Bank.Commands.ImportBankStatement;
using FluentAssertions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using IBankStatementRepository = global::ERP.Modules.Finance.Domain.Bank.IBankStatementRepository;

namespace ERP.Modules.Finance.IntegrationTests.Bank;

/// <summary>
/// Full CSV import round-trip through the real MediatR pipeline - re-import of an identical file is a no-op
/// (Business Rule 8), and a file with an internally duplicated line is imported with the duplicate skipped
/// and reported (docs/specifications/usecases/finance/BankManagement.md's own Integration Test list).
/// </summary>
public class BankStatementImportTests : BankIntegrationTestBase
{
    private static byte[] Csv(string content) => Encoding.UTF8.GetBytes(content);

    private async Task<Guid> CreateBankAccountAsync(ISender sender, Guid bankGlAccountId, string code = "BANK-001") =>
        await sender.Send(
            new CreateBankAccountCommand(code, "Operating Account", "First National Bank", null, "1234567890", null, null, bankGlAccountId, null, 0m, EffectiveDate));

    [Fact]
    public async Task Import_Should_CreateStatement_And_Lines_FromCsv()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (_, _, bankGlAccountId, _, _) = await SetupAsync(sender);
        var bankAccountId = await CreateBankAccountAsync(sender, bankGlAccountId);

        var csv = Csv("Date,Description,Amount,Reference\n2026-01-05,Deposit,100.00,REF1\n2026-01-06,Fee,-10.00,REF2\n");

        var result = await sender.Send(
            new ImportBankStatementCommand(
                bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), 0m, 90m, "statement.csv", csv));

        result.WasAlreadyImported.Should().BeFalse();
        result.LinesImported.Should().Be(2);
        result.LinesSkippedAsDuplicate.Should().Be(0);

        var statementRepository = scope.ServiceProvider.GetRequiredService<IBankStatementRepository>();
        var statement = await statementRepository.GetByIdAsync(result.BankStatementId);
        statement!.Lines.Should().HaveCount(2);
    }

    [Fact]
    public async Task Reimport_OfIdenticalFile_Should_BeNoOp_And_ReturnExistingStatement()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (_, _, bankGlAccountId, _, _) = await SetupAsync(sender);
        var bankAccountId = await CreateBankAccountAsync(sender, bankGlAccountId);

        var csv = Csv("Date,Description,Amount,Reference\n2026-01-05,Deposit,100.00,REF1\n");
        var command = new ImportBankStatementCommand(
            bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), 0m, 100m, "statement.csv", csv);

        var first = await sender.Send(command);
        var second = await sender.Send(command);

        second.WasAlreadyImported.Should().BeTrue();
        second.BankStatementId.Should().Be(first.BankStatementId);

        var statementRepository = scope.ServiceProvider.GetRequiredService<IBankStatementRepository>();
        var statement = await statementRepository.GetByIdAsync(first.BankStatementId);
        statement!.Lines.Should().HaveCount(1);
    }

    [Fact]
    public async Task Import_Should_SkipInternallyDuplicatedLine_And_ReportIt()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (_, _, bankGlAccountId, _, _) = await SetupAsync(sender);
        var bankAccountId = await CreateBankAccountAsync(sender, bankGlAccountId);

        var csv = Csv("Date,Description,Amount,Reference\n2026-01-05,Deposit,100.00,REF1\n2026-01-05,Deposit,100.00,REF1\n");

        var result = await sender.Send(
            new ImportBankStatementCommand(
                bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31), 0m, 100m, "statement.csv", csv));

        result.LinesImported.Should().Be(1);
        result.LinesSkippedAsDuplicate.Should().Be(1);
    }

    [Fact]
    public async Task Import_Should_SkipLine_AlreadySeenInAnEarlierStatement_ForSameBankAccount()
    {
        using var scope = Provider.CreateScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        var (_, _, bankGlAccountId, _, _) = await SetupAsync(sender);
        var bankAccountId = await CreateBankAccountAsync(sender, bankGlAccountId);

        var firstCsv = Csv("Date,Description,Amount,Reference\n2026-01-05,Deposit,100.00,REF1\n");
        await sender.Send(
            new ImportBankStatementCommand(
                bankAccountId, new DateOnly(2026, 1, 15), new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 15), 0m, 100m, "statement1.csv", firstCsv));

        // A different file (different byte content/period) that happens to re-print the same real-world line.
        var secondCsv = Csv("Date,Description,Amount,Reference\n2026-01-05,Deposit,100.00,REF1\n2026-01-20,Withdrawal,-30.00,REF2\n");
        var secondResult = await sender.Send(
            new ImportBankStatementCommand(
                bankAccountId, new DateOnly(2026, 1, 31), new DateOnly(2026, 1, 10), new DateOnly(2026, 1, 31), 100m, 70m, "statement2.csv", secondCsv));

        secondResult.LinesImported.Should().Be(1);
        secondResult.LinesSkippedAsDuplicate.Should().Be(1);
    }
}
