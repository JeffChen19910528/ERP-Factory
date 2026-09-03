using ERP.Modules.Customer.Domain.Customers;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using CustomerAggregate = global::ERP.Modules.Customer.Domain.Customers.Customer;

namespace ERP.Modules.Customer.UnitTests.Domain;

public class CustomerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CustomerAggregate CreateCustomer() =>
        CustomerAggregate.Create(TenantId, CompanyId, "cust-001", "Acme Trading", CustomerType.Organization, CustomerCategory.Standard, ActorId);

    [Fact]
    public void Create_Should_CreateDraftCustomer()
    {
        var customer = CreateCustomer();

        customer.Code.Should().Be("CUST-001");
        customer.Status.Should().Be(CustomerStatus.Draft);
        customer.CreditLimit.Should().Be(0m);
        customer.DomainEvents.Should().ContainSingle(e => e.GetType().Name == "CustomerCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_CodeMissing()
    {
        var act = () => CustomerAggregate.Create(TenantId, CompanyId, " ", "Acme", CustomerType.Organization, CustomerCategory.Standard, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_CODE_REQUIRED");
    }

    [Fact]
    public void FullLifecycle_Should_TransitionThroughAllStates()
    {
        var customer = CreateCustomer();

        customer.Activate(ActorId);
        customer.Status.Should().Be(CustomerStatus.Active);
        customer.CanTransact().Should().BeTrue();

        customer.Block("Fraud suspected", ActorId);
        customer.Status.Should().Be(CustomerStatus.Blocked);
        customer.CanTransact().Should().BeFalse();

        customer.Unblock(ActorId);
        customer.Status.Should().Be(CustomerStatus.Active);

        customer.Deactivate(ActorId);
        customer.Status.Should().Be(CustomerStatus.Inactive);

        customer.Archive(ActorId);
        customer.Status.Should().Be(CustomerStatus.Archived);
        customer.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public void Block_Should_Throw_When_ReasonMissing()
    {
        var customer = CreateCustomer();
        customer.Activate(ActorId);

        var act = () => customer.Block(" ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_BLOCK_REASON_REQUIRED");
    }

    [Fact]
    public void Block_Should_Throw_When_NotActive()
    {
        var customer = CreateCustomer();

        var act = () => customer.Block("reason", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_INVALID_TRANSITION");
    }

    [Fact]
    public void Archive_Should_Throw_When_NotInactive()
    {
        var customer = CreateCustomer();

        var act = () => customer.Archive(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "CUSTOMER_INVALID_TRANSITION");
    }

    [Fact]
    public void ChangeCreditLimit_Should_Throw_When_Negative()
    {
        var customer = CreateCustomer();

        var act = () => customer.ChangeCreditLimit(-1, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_CREDIT_LIMIT_INVALID");
    }

    [Fact]
    public void ChangeCreditLimit_Should_UpdateValue()
    {
        var customer = CreateCustomer();

        customer.ChangeCreditLimit(500000m, ActorId);

        customer.CreditLimit.Should().Be(500000m);
    }

    [Fact]
    public void ChangeCreditRating_Should_UpdateValue()
    {
        var customer = CreateCustomer();

        customer.ChangeCreditRating(CreditRating.High, ActorId);

        customer.CreditRating.Should().Be(CreditRating.High);
    }

    [Fact]
    public void AddAddress_Should_ClearPreviousPrimary_ForSameType()
    {
        var customer = CreateCustomer();
        customer.AddAddress(CustomerAddressType.Billing, "123 Main St", null, "Taipei", null, "10001", "TW", isPrimary: true, ActorId);

        customer.AddAddress(CustomerAddressType.Billing, "456 Second St", null, "Taipei", null, "10002", "TW", isPrimary: true, ActorId);

        customer.Addresses.Should().ContainSingle(a => a.IsPrimary);
        customer.Addresses.Single(a => a.Line1 == "123 Main St").IsPrimary.Should().BeFalse();
    }

    [Fact]
    public void AddContact_Should_ClearPreviousPrimary()
    {
        var customer = CreateCustomer();
        customer.AddContact("John Doe", "Manager", "john@example.com", "12345", isPrimary: true, ActorId);

        customer.AddContact("Jane Doe", "CFO", "jane@example.com", "67890", isPrimary: true, ActorId);

        customer.Contacts.Should().ContainSingle(c => c.IsPrimary);
        customer.Contacts.Single(c => c.Name == "John Doe").IsPrimary.Should().BeFalse();
    }

    [Fact]
    public void AddContact_Should_Throw_When_NameMissing()
    {
        var customer = CreateCustomer();

        var act = () => customer.AddContact(" ", null, null, null, false, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "CUSTOMER_CONTACT_NAME_REQUIRED");
    }
}
