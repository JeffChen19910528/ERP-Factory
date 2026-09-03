using ERP.Modules.Finance.Domain.AccountsPayable;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.AccountsPayable;

public class SupplierInvoiceRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly SupplierInvoiceRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SupplierId = Guid.NewGuid();
    private static readonly Guid PayableAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly InvoiceDate = new(2026, 1, 15);
    private static readonly DateOnly DueDate = new(2026, 2, 14);

    public SupplierInvoiceRepositoryTests() => _repository = new SupplierInvoiceRepository(_factory.Context);

    private static SupplierInvoiceLineInput Line(decimal amount) => new(Guid.NewGuid(), amount, null);

    private static SupplierInvoice CreateInvoice(string invoiceNumber = "INV-0001") =>
        SupplierInvoice.Create(
            TenantId, CompanyId, invoiceNumber, SupplierId, null, null, PayableAccountId, FiscalPeriodId, InvoiceDate, DueDate, "Test",
            [Line(100)], ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_WithLines()
    {
        var invoice = CreateInvoice();
        _repository.Add(invoice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(invoice.Id);

        loaded.Should().NotBeNull();
        loaded!.Lines.Should().HaveCount(1);
        loaded.TotalAmount.Should().Be(100);
        loaded.Status.Should().Be(SupplierInvoiceStatus.Draft);
        loaded.InvoiceNumber.Should().Be("INV-0001");
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindInvoice()
    {
        var invoice = CreateInvoice();
        invoice.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        invoice.AttachWorkflowInstance(workflowInstanceId, ActorId);
        _repository.Add(invoice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(invoice.Id);
    }

    [Fact]
    public async Task ExistsWithNumberInCompanyAsync_Should_DetectDuplicates()
    {
        var invoice = CreateInvoice("INV-DUP");
        _repository.Add(invoice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "INV-DUP")).Should().BeTrue();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "INV-OTHER")).Should().BeFalse();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "INV-DUP", invoice.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task GetApprovedByCompanyAsync_Should_ReturnOnlyApproved()
    {
        var draft = CreateInvoice("INV-DRAFT");
        var approved = CreateInvoice("INV-APPROVED");
        approved.Submit(ActorId);
        approved.Approve(Guid.NewGuid(), ActorId);
        _repository.Add(draft);
        _repository.Add(approved);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await _repository.GetApprovedByCompanyAsync(CompanyId);

        result.Should().ContainSingle(i => i.InvoiceNumber == "INV-APPROVED");
    }

    public void Dispose() => _factory.Dispose();
}
