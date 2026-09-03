using ERP.Modules.Finance.Application.Vouchers.Services;
using ERP.Modules.Finance.Domain.Vouchers;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;

namespace ERP.Modules.Finance.IntegrationTests.Vouchers;

/// <summary>Cross-company isolation for Voucher - mirrors GeneralLedgerCompanyGuardTests exactly.</summary>
public class VoucherCompanyGuardTests
{
    private static readonly Guid ActorId = Guid.NewGuid();

    private static Voucher CreateVoucher(Guid companyId) =>
        Voucher.Create(
            Guid.NewGuid(), companyId, "PV-0001", VoucherType.Payment, Guid.NewGuid(), new DateOnly(2026, 1, 15), "Test",
            [new VoucherLineInput(Guid.NewGuid(), 100, 0, null, null), new VoucherLineInput(Guid.NewGuid(), 0, 100, null, null)], ActorId);

    [Fact]
    public void EnsureBelongsToCompany_Should_Throw_When_DifferentCompany()
    {
        var voucher = CreateVoucher(Guid.NewGuid());

        var act = () => voucher.EnsureBelongsToCompany(Guid.NewGuid());

        act.Should().Throw<EntityNotFoundException>();
    }

    [Fact]
    public void EnsureBelongsToCompany_Should_NotThrow_When_SameCompany()
    {
        var companyId = Guid.NewGuid();
        var voucher = CreateVoucher(companyId);

        var act = () => voucher.EnsureBelongsToCompany(companyId);

        act.Should().NotThrow();
    }
}
