using ERP.Modules.Finance.Domain.Vouchers;
using ERP.Modules.Finance.Infrastructure.Persistence.Repositories;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Vouchers;

public class VoucherRepositoryTests : IDisposable
{
    private readonly FinanceDbContextFactory _factory = new();
    private readonly VoucherRepository _repository;
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid FiscalPeriodId = Guid.NewGuid();
    private static readonly DateOnly PostingDate = new(2026, 1, 15);

    public VoucherRepositoryTests() => _repository = new VoucherRepository(_factory.Context);

    private static VoucherLineInput Line(decimal debit, decimal credit) => new(Guid.NewGuid(), debit, credit, null, null);

    private static Voucher CreateVoucher(string voucherNumber = "PV-0001") =>
        Voucher.Create(TenantId, CompanyId, voucherNumber, VoucherType.Payment, FiscalPeriodId, PostingDate, "Test Voucher", [Line(100, 0), Line(0, 100)], ActorId);

    [Fact]
    public async Task Add_Then_GetById_Should_RoundTrip_WithLines()
    {
        var voucher = CreateVoucher();
        _repository.Add(voucher);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByIdAsync(voucher.Id);

        loaded.Should().NotBeNull();
        loaded!.Lines.Should().HaveCount(2);
        loaded.TotalDebit.Should().Be(100);
        loaded.TotalCredit.Should().Be(100);
        loaded.Status.Should().Be(VoucherStatus.Draft);
        loaded.VoucherNumber.Should().Be("PV-0001");
    }

    [Fact]
    public async Task GetByWorkflowInstanceIdAsync_Should_FindVoucher()
    {
        var voucher = CreateVoucher();
        voucher.Submit(ActorId);
        var workflowInstanceId = Guid.NewGuid();
        voucher.AttachWorkflowInstance(workflowInstanceId, ActorId);
        _repository.Add(voucher);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var loaded = await _repository.GetByWorkflowInstanceIdAsync(workflowInstanceId);

        loaded.Should().NotBeNull();
        loaded!.Id.Should().Be(voucher.Id);
    }

    [Fact]
    public async Task ExistsWithNumberInCompanyAsync_Should_DetectDuplicates()
    {
        var voucher = CreateVoucher("PV-DUP");
        _repository.Add(voucher);
        await _factory.Context.SaveChangesAsync();
        _factory.Context.ChangeTracker.Clear();

        var exists = await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "PV-DUP");
        exists.Should().BeTrue();

        var existsElsewhere = await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "PV-OTHER");
        existsElsewhere.Should().BeFalse();

        var existsExcludingSelf = await _repository.ExistsWithNumberInCompanyAsync(CompanyId, "PV-DUP", voucher.Id);
        existsExcludingSelf.Should().BeFalse();
    }

    public void Dispose() => _factory.Dispose();
}
