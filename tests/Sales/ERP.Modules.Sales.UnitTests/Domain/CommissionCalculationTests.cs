using ERP.Modules.Sales.Domain.CommissionCalculations;
using ERP.SharedKernel.Exceptions;
using FluentAssertions;
using Xunit;
using CommissionCalculationAggregate = global::ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation;

namespace ERP.Modules.Sales.UnitTests.Domain;

public class CommissionCalculationTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();

    private static CommissionCalculationAggregate Create(decimal orderTotal = 15000m, decimal computedAmount = 350m) =>
        CommissionCalculationAggregate.Create(
            TenantId, CompanyId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), orderTotal, computedAmount, ActorId);

    [Fact]
    public void Create_Should_CreatePendingCalculation()
    {
        var calculation = Create();

        calculation.Status.Should().Be(CommissionCalculationStatus.Pending);
        calculation.ComputedAmount.Should().Be(350m);
        calculation.DomainEvents.Should().Contain(e => e.GetType().Name == "CommissionCalculationCreated");
    }

    [Fact]
    public void Create_Should_Throw_When_OrderTotalNegative()
    {
        var act = () => CommissionCalculationAggregate.Create(
            TenantId, CompanyId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), -1m, 10m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_CALCULATION_ORDER_TOTAL_INVALID");
    }

    [Fact]
    public void Create_Should_Throw_When_ComputedAmountNegative()
    {
        var act = () => CommissionCalculationAggregate.Create(
            TenantId, CompanyId, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), 100m, -1m, ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_CALCULATION_COMPUTED_AMOUNT_INVALID");
    }

    [Fact]
    public void Approve_Should_Succeed_WhenPending()
    {
        var calculation = Create();

        calculation.Approve(ActorId);

        calculation.Status.Should().Be(CommissionCalculationStatus.Approved);
        calculation.DomainEvents.Should().Contain(e => e.GetType().Name == "CommissionCalculationApproved");
    }

    [Fact]
    public void Approve_Should_Throw_When_NotPending()
    {
        var calculation = Create();
        calculation.Approve(ActorId);

        var act = () => calculation.Approve(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "COMMISSION_CALCULATION_INVALID_TRANSITION");
    }

    [Fact]
    public void Reject_Should_Succeed_WhenPending()
    {
        var calculation = Create();

        calculation.Reject("Looks wrong", ActorId);

        calculation.Status.Should().Be(CommissionCalculationStatus.Rejected);
        calculation.RejectionReason.Should().Be("Looks wrong");
    }

    [Fact]
    public void Reject_Should_Throw_When_ReasonEmpty()
    {
        var calculation = Create();

        var act = () => calculation.Reject("  ", ActorId);

        act.Should().Throw<DomainException>().Where(e => e.ErrorCode == "COMMISSION_CALCULATION_REJECTION_REASON_REQUIRED");
    }

    [Fact]
    public void Settle_Should_Succeed_WhenApproved()
    {
        var calculation = Create();
        calculation.Approve(ActorId);

        calculation.Settle(ActorId);

        calculation.Status.Should().Be(CommissionCalculationStatus.Settled);
    }

    [Fact]
    public void Settle_Should_Throw_When_NotApproved()
    {
        var calculation = Create();

        var act = () => calculation.Settle(ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "COMMISSION_CALCULATION_INVALID_TRANSITION");
    }

    [Fact]
    public void Void_Should_Succeed_FromPendingOrApproved()
    {
        var pending = Create();
        pending.Void("Order cancelled", ActorId);
        pending.Status.Should().Be(CommissionCalculationStatus.Voided);

        var approved = Create();
        approved.Approve(ActorId);
        approved.Void("Order returned", ActorId);
        approved.Status.Should().Be(CommissionCalculationStatus.Voided);
    }

    [Fact]
    public void Void_Should_Throw_When_Settled()
    {
        var calculation = Create();
        calculation.Approve(ActorId);
        calculation.Settle(ActorId);

        var act = () => calculation.Void("Too late", ActorId);

        act.Should().Throw<BusinessRuleViolationException>().Where(e => e.ErrorCode == "COMMISSION_CALCULATION_INVALID_TRANSITION");
    }
}
