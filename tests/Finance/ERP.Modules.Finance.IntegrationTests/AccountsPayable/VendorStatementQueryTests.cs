using ERP.Modules.Finance.Application.AccountsPayable.Queries.GetVendorStatement;
using ERP.Modules.Finance.Domain.AccountsPayable;
using ERP.Modules.Finance.Infrastructure.Persistence.ReadStores;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.AccountsPayable;

/// <summary>Running balance correctness, per docs/specifications/usecases/finance/AccountsPayable.md's own
/// Integration Test list.</summary>
public class VendorStatementQueryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid PayableAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();

    [Fact]
    public async Task GetAsync_Should_ComputeRunningBalance_AcrossInvoiceAndCreditNote()
    {
        var invoice = SupplierInvoice.Create(
            TenantId, CompanyId, "INV-0001", SupplierId, null, null, PayableAccountId, FiscalPeriodId, new DateOnly(2026, 1, 5),
            new DateOnly(2026, 2, 4), "Test Invoice", [new SupplierInvoiceLineInput(Guid.NewGuid(), 500m, null)], ActorId);
        invoice.Submit(ActorId);
        invoice.Approve(Guid.NewGuid(), ActorId);

        var invoiceRepo = new SupplierInvoiceRepository(_factory.Context);
        invoiceRepo.Add(invoice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var reloadedInvoice = await invoiceRepo.GetByIdAsync(invoice.Id);
        var note = SupplierNote.Create(
            TenantId, CompanyId, "CN-0001", SupplierNoteType.Credit, reloadedInvoice!.Id, FiscalPeriodId, new DateOnly(2026, 1, 10),
            "Test Note", [new SupplierNoteLineInput(Guid.NewGuid(), 100m, null)], ActorId);
        note.Submit(ActorId);
        note.Approve(Guid.NewGuid(), ActorId);

        var noteRepo = new SupplierNoteRepository(_factory.Context);
        noteRepo.Add(note);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var readStore = new VendorStatementReadStore(_factory.Context);
        var result = await readStore.GetAsync(new GetVendorStatementQuery(CompanyId, SupplierId, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)));

        result.Rows.Should().HaveCount(2);
        result.Rows[0].DocumentType.Should().Be("SupplierInvoice");
        result.Rows[0].RunningBalance.Should().Be(500m);
        result.Rows[1].DocumentType.Should().Be("CreditNote");
        result.Rows[1].RunningBalance.Should().Be(400m);
        result.ClosingBalance.Should().Be(400m);
    }

    [Fact]
    public async Task GetAsync_Should_ReturnEmpty_When_NoActivity()
    {
        var readStore = new VendorStatementReadStore(_factory.Context);

        var result = await readStore.GetAsync(new GetVendorStatementQuery(CompanyId, SupplierId, new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)));

        result.Rows.Should().BeEmpty();
        result.ClosingBalance.Should().Be(0m);
    }

    public void Dispose() => _factory.Dispose();
}
