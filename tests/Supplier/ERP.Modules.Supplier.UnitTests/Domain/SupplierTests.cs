using ERP.Modules.Supplier.Domain.Suppliers;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using SupplierAggregate = global::ERP.Modules.Supplier.Domain.Suppliers.Supplier;

namespace ERP.Modules.Supplier.UnitTests.Domain;

public class SupplierTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static SupplierAggregate CreateSupplier() =>
        SupplierAggregate.Create(TenantId, CompanyId, "sup-001", "Acme Supply Co", SupplierType.Organization, SupplierCategory.Standard, ActorId);

    [Fact]
    public void Create_Should_CreateDraftSupplier()
    {
        var supplier = CreateSupplier();

        supplier.Code.Should().Be("SUP-001");
        supplier.Status.Should().Be(SupplierStatus.Draft);
        supplier.PaymentTermDays.Should().Be(0);
        supplier.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "SupplierCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_NameMissing()
    {
        var act = () => SupplierAggregate.Create(TenantId, CompanyId, "sup-001", " ", SupplierType.Organization, SupplierCategory.Standard, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SUPPLIER_NAME_REQUIRED");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var supplier = CreateSupplier();

        supplier.Activate(ActorId);
        supplier.Status.Should().Be(SupplierStatus.Active);
        supplier.CanTransact().Should().BeTrue();

        supplier.Block("Quality issues", ActorId);
        supplier.Status.Should().Be(SupplierStatus.Blocked);
        supplier.CanTransact().Should().BeFalse();

        supplier.Unblock(ActorId);
        supplier.Status.Should().Be(SupplierStatus.Active);

        supplier.Deactivate(ActorId);
        supplier.Status.Should().Be(SupplierStatus.Inactive);

        supplier.Archive(ActorId);
        supplier.Status.Should().Be(SupplierStatus.Archived);
        supplier.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Block_Should_Throw_When_NotActive()
    {
        var supplier = CreateSupplier();

        var act = () => supplier.Block("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "SUPPLIER_INVALID_TRANSITION");
    }

    [Fact]
    public void ChangePaymentTerm_Should_Throw_When_Negative()
    {
        var supplier = CreateSupplier();

        var act = () => supplier.ChangePaymentTerm(-1, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SUPPLIER_PAYMENT_TERM_INVALID");
    }

    [Fact]
    public void ChangePaymentTerm_Should_UpdateValue()
    {
        var supplier = CreateSupplier();

        supplier.ChangePaymentTerm(30, ActorId);

        supplier.PaymentTermDays.Should().Be(30);
    }

    [Fact]
    public void ChangeRating_Should_UpdateValue()
    {
        var supplier = CreateSupplier();

        supplier.ChangeRating(SupplierRating.High, ActorId);

        supplier.Rating.Should().Be(SupplierRating.High);
    }

    [Fact]
    public void AddAddress_Should_ClearPreviousPrimary_ForSameType()
    {
        var supplier = CreateSupplier();
        supplier.AddAddress(SupplierAddressType.Billing, "1 Factory Rd", null, "Taipei", null, "10001", "TW", isPrimary: true, ActorId);

        supplier.AddAddress(SupplierAddressType.Billing, "2 Factory Rd", null, "Taipei", null, "10002", "TW", isPrimary: true, ActorId);

        supplier.Addresses.Should().ContainSingle(a => a.IsPrimary);
    }

    [Fact]
    public void AddContact_Should_Throw_When_NameMissing()
    {
        var supplier = CreateSupplier();

        var act = () => supplier.AddContact(" ", null, null, null, false, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "SUPPLIER_CONTACT_NAME_REQUIRED");
    }
}
