using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetAccountsPayableAging;
using ERP.Modules.Finance.Domain.AccountsPayable;
using ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.AccountsPayable;

/// <summary>Aging bucket correctness, per docs/specifications/usecases/finance/AccountsPayable.md's own
/// Integration Test list.</summary>
public class AccountsPayableAgingQueryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid PayableAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();

    private SupplierInvoiceRepository Repo() => new(_factory.Context);

    private static SupplierInvoice ApprovedInvoice(string number, DateOnly invoiceDate, DateOnly dueDate, decimal amount)
    {
        var invoice = SupplierInvoice.Create(
            TenantId, CompanyId, number, SupplierId, null, null, PayableAccountId, FiscalPeriodId, invoiceDate, dueDate, "Test",
            [new SupplierInvoiceLineInput(Guid.NewGuid(), amount, null)], ActorId);
        invoice.Submit(ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);
        return invoice;
    }

    [Fact]
    public async Task GetAsync_Should_BucketOutstandingByDueDate()
    {
        var asOfDate = new DateOnly(2026, 6, 1);

        var current = ApprovedInvoice("INV-CURRENT", new DateOnly(2026, 5, 1), new DateOnly(2026, 6, 15), 100m);
        var days1To30 = ApprovedInvoice("INV-1-30", new DateOnly(2026, 4, 1), new DateOnly(2026, 5, 20), 200m);
        var days90Plus = ApprovedInvoice("INV-90PLUS", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 15), 300m);

        var repo = Repo();
        repo.Add(current);
        repo.Add(days1To30);
        repo.Add(days90Plus);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var readStore = new AccountsPayableAgingReadStore(_factory.Context);
        var result = await readStore.GetAsync(new GetAccountsPayableAgingQuery(CompanyId, asOfDate));

        result.Rows.Should().ContainSingle();
        var row = result.Rows.Single();
        row.Current.Should().Be(100m);
        row.Days1To30.Should().Be(200m);
        row.Days90Plus.Should().Be(300m);
        row.Total.Should().Be(600m);
    }

    [Fact]
    public async Task GetAsync_Should_ExcludeFullyPaidInvoices()
    {
        var invoice = ApprovedInvoice("INV-PAID", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 15), 100m);
        invoice.RecordPayment(100m, ActorId);

        var repo = Repo();
        repo.Add(invoice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var readStore = new AccountsPayableAgingReadStore(_factory.Context);
        var result = await readStore.GetAsync(new GetAccountsPayableAgingQuery(CompanyId, new DateOnly(2026, 6, 1)));

        result.Rows.Should().BeEmpty();
        result.Total.Should().Be(0m);
    }

    [Fact]
    public async Task GetAsync_Should_ReturnEmpty_When_NoInvoices()
    {
        var readStore = new AccountsPayableAgingReadStore(_factory.Context);

        var result = await readStore.GetAsync(new GetAccountsPayableAgingQuery(CompanyId, new DateOnly(2026, 6, 1)));

        result.Rows.Should().BeEmpty();
        result.Total.Should().Be(0m);
    }

    public void Dispose() => _factory.Dispose();
}
