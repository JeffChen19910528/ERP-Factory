using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Closing;

/// <summary>Acceptance Criterion 11 - Financial Closing never creates a JournalEntry, never creates a Voucher,
/// and never touches LedgerBalance directly; it only ever orchestrates the pre-existing FiscalYear transitions
/// (docs/specifications/usecases/finance/FinancialClosing.md). An actual grep over every .cs source file under
/// every Closing/ folder in the Finance module - not a reflection proxy - since the concern is literally "does
/// this feature's own source code ever construct/call one of these ledger-mutating types."</summary>
public sealed class ClosingNeverTouchesLedgerTests
{
    private static readonly string[] ForbiddenPatterns =
    [
        "JournalEntry.Create", "JournalEntryAggregate.Create", "new JournalEntry(",
        "Voucher.Create", "VoucherAggregate.Create", "new Voucher(",
        "LedgerBalance.Create", "new LedgerBalance(", "ILedgerBalanceRepository"
    ];

    /// <summary>Strips single-line ('//') and XML-doc ('///') comment lines before scanning - the Closing
    /// feature's own source is heavily documented with intent comments that legitimately name
    /// JournalEntry/Voucher/LedgerBalance while explaining that this feature never touches them; only actual
    /// code lines are meaningful for this check.</summary>
    private static string StripCommentLines(string content) =>
        string.Join('\n', content.Split('\n').Where(line => !line.TrimStart().StartsWith("//", StringComparison.Ordinal)));

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "ERP.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("Could not locate repository root (ERP.slnx) from " + AppContext.BaseDirectory);
    }

    private static IEnumerable<string> FindClosingSourceFiles()
    {
        var root = FindRepositoryRoot();
        var financeModuleRoot = Path.Combine(root, "src", "Modules", "Finance");

        return Directory.EnumerateDirectories(financeModuleRoot, "Closing", SearchOption.AllDirectories)
            .SelectMany(dir => Directory.EnumerateFiles(dir, "*.cs", SearchOption.AllDirectories));
    }

    [Fact]
    public void ClosingSourceFiles_Should_Exist_As_A_SanityCheck_On_The_PathResolution()
    {
        var files = FindClosingSourceFiles().ToList();

        files.Should().NotBeEmpty("the path-resolution logic itself must find the Closing/ source folders, or this test would pass vacuously.");
        files.Should().Contain(f => f.EndsWith("PeriodClosing.cs", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ClosingSourceFiles_Should_Never_Reference_JournalEntryOrVoucherCreation_Or_LedgerBalance()
    {
        var violations = new List<string>();

        foreach (var file in FindClosingSourceFiles())
        {
            var content = StripCommentLines(File.ReadAllText(file));
            foreach (var pattern in ForbiddenPatterns)
            {
                if (content.Contains(pattern, StringComparison.Ordinal))
                {
                    violations.Add($"{file}: contains '{pattern}'");
                }
            }
        }

        violations.Should().BeEmpty(
            "Financial Closing must never create a Journal Entry/Voucher or touch LedgerBalance directly - it only ever orchestrates " +
            "the pre-existing FiscalYear.CloseFiscalPeriod/ReopenFiscalPeriod/PrepareClosing/CompleteYearEndClosing/ReopenYear.");
    }
}
