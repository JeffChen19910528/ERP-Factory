using ERP.Modules.Finance.Domain.AccountsReceivable;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.AccountsReceivable;

public class CustomerInvoiceRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly CustomerInvoiceRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid CustomerId = Guid.NewGuid();
    private static readonly Guid ReceivableAccountId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly InvoiceDate = new(2026, 1, 15);
    private static readonly DateOnly DueDate = new(2026, 2, 14);

    public CustomerInvoiceRepositoryTests() => _repository = new CustomerInvoiceRepository(_factory.Context);

    private static CustomerInvoiceLineInput Line(decimal amount) => new(Guid.NewGuid(), amount, null);

    private static CustomerInvoice CreateInvoice(string invoiceNumber = "CINV-0001") =>
        CustomerInvoice.Create(
            TenantId, CompanyId, invoiceNumber, CustomerId, null, ReceivableAccountId, FiscalPeriodId, InvoiceDate, DueDate, "Test",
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
        loaded.Status.Should().Be(CustomerInvoiceStatus.Draft);
        loaded.InvoiceNumber.Should().Be("CINV-0001");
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
        var invoice = CreateInvoice("CINV-DUP");
        _repository.Add(invoice);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "CINV-DUP")).Should().BeTrue();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "CINV-OTHER")).Should().BeFalse();
        (await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "CINV-DUP", invoice.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task GetApprovedByCompanyAsync_Should_ReturnOnlyApproved()
    {
        var draft = CreateInvoice("CINV-DRAFT");
        var approved = CreateInvoice("CINV-APPROVED");
        approved.Submit(ActorId);
        approved.Approve(Guid.NewGuid(), ActorId);
        _repository.Add(draft);
        _repository.Add(approved);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var result = await _repository.GetApprovedByCompanyAsync(CompanyId);

        result.Should().ContainSingle(i => i.InvoiceNumber == "CINV-APPROVED");
    }

    public void Dispose() => _factory.Dispose();
}
