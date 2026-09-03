using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.Sales.Application.CommissionCalculations.EventHandlers;
using ERP.Modules.Sales.Application.CommissionPlans.Services;
using ERP.SharedKernel.Domain;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using CommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;
using SalesOrderAggregate = global::ERP.Modules.Sales.Domain.SalesOrders.SalesOrder;
using SalesOrderClosed = global::ERP.Modules.Sales.Domain.SalesOrders.Events.SalesOrderClosed;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.UnitTests.Application;

/// <summary>
/// End-to-end-style test (within the Sales module boundary) proving that closing a Sales Order actually
/// produces a Commission Calculation with the correct computed amount - the real SalesOrder aggregate is
/// driven through Create -&gt; AddLine -&gt; Submit -&gt; Approve -&gt; Close exactly like a real workflow would,
/// then the handler is invoked with the resulting SalesOrderClosed event. ICommissionResolver is mocked
/// (it is Rule-Engine-backed and already covered by DefaultCommissionResolverTests); everything else here
/// is real domain/application code.
/// </summary>
public class SalesOrderClosedCommissionHandlerTests
{
    private static readonly Guid TenantId = Guid.NewGuid();
    private static readonly Guid CompanyId = Guid.NewGuid();
    private static readonly Guid ActorId = Guid.NewGuid();
    private static readonly Guid SalespersonId = Guid.NewGuid();

    private static SalesOrderAggregate CreateClosedOrder(Guid? salespersonId)
    {
        var order = SalesOrderAggregate.Create(
            TenantId, CompanyId, "SO-100", Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), null, 1.0m,
            new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 10), salespersonId, null, null, null, null, ActorId);

        order.AddLine(Guid.NewGuid(), 10m, 1500m, 0m, null, null, null, ActorId);
        order.Submit(ActorId);
        order.Approve(ActorId);
        order.Close(ActorId);
        return order;
    }

    private static (Mock<SalesOrderRepository> SalesOrders, Mock<CommissionCalculationRepository> Calculations,
        Mock<ICommissionResolver> Resolver, Mock<IUnitOfWork> UnitOfWork) BuildMocks() =>
        (new Mock<SalesOrderRepository>(), new Mock<CommissionCalculationRepository>(), new Mock<ICommissionResolver>(), new Mock<IUnitOfWork>());

    private static SalesOrderClosedCommissionHandler BuildHandler(
        Mock<SalesOrderRepository> salesOrders, Mock<CommissionCalculationRepository> calculations,
        Mock<ICommissionResolver> resolver, Mock<IUnitOfWork> unitOfWork) =>
        new(salesOrders.Object, calculations.Object, resolver.Object, unitOfWork.Object,
            new Mock<ILogger<SalesOrderClosedCommissionHandler>>().Object);

    [Fact]
    public async Task Handle_Should_CreateCommissionCalculation_WithResolvedAmount_When_PlanMatches()
    {
        var order = CreateClosedOrder(SalespersonId);
        var (salesOrders, calculations, resolver, unitOfWork) = BuildMocks();

        salesOrders.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        calculations.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync((ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation?)null);

        var commissionPlanId = Guid.NewGuid();
        resolver.Setup(r => r.ResolveAsync(order.CompanyId, SalespersonId, null, order.TotalAmount, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CommissionResolution(commissionPlanId, 300m));

        ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation? added = null;
        calculations.Setup(r => r.Add(It.IsAny<ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation>()))
            .Callback<ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation>(c => added = c);

        var handler = BuildHandler(salesOrders, calculations, resolver, unitOfWork);

        await handler.Handle(new DomainEventNotification<SalesOrderClosed>(new SalesOrderClosed(order.Id)), CancellationToken.None);

        added.Should().NotBeNull();
        added!.SalesOrderId.Should().Be(order.Id);
        added.SalespersonId.Should().Be(SalespersonId);
        added.CommissionPlanId.Should().Be(commissionPlanId);
        added.ComputedAmount.Should().Be(300m);
        added.OrderTotal.Should().Be(order.TotalAmount);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_Should_NotCreateCalculation_When_OrderHasNoSalesperson()
    {
        var order = CreateClosedOrder(salespersonId: null);
        var (salesOrders, calculations, resolver, unitOfWork) = BuildMocks();
        salesOrders.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var handler = BuildHandler(salesOrders, calculations, resolver, unitOfWork);

        await handler.Handle(new DomainEventNotification<SalesOrderClosed>(new SalesOrderClosed(order.Id)), CancellationToken.None);

        calculations.Verify(r => r.Add(It.IsAny<ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation>()), Times.Never);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Should_NotCreateCalculation_When_NoCommissionPlanMatches()
    {
        var order = CreateClosedOrder(SalespersonId);
        var (salesOrders, calculations, resolver, unitOfWork) = BuildMocks();
        salesOrders.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);
        calculations.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync((ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation?)null);
        resolver.Setup(r => r.ResolveAsync(
                order.CompanyId, SalespersonId, null, order.TotalAmount, order.OrderDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync((CommissionResolution?)null);

        var handler = BuildHandler(salesOrders, calculations, resolver, unitOfWork);

        await handler.Handle(new DomainEventNotification<SalesOrderClosed>(new SalesOrderClosed(order.Id)), CancellationToken.None);

        calculations.Verify(r => r.Add(It.IsAny<ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation>()), Times.Never);
        unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_Should_BeIdempotent_When_CalculationAlreadyExistsForOrder()
    {
        var order = CreateClosedOrder(SalespersonId);
        var (salesOrders, calculations, resolver, unitOfWork) = BuildMocks();
        salesOrders.Setup(r => r.GetByIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        var existing = ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation.Create(
            TenantId, CompanyId, order.Id, SalespersonId, Guid.NewGuid(), order.TotalAmount, 100m, ActorId);
        calculations.Setup(r => r.GetBySalesOrderIdAsync(order.Id, It.IsAny<CancellationToken>())).ReturnsAsync(existing);

        var handler = BuildHandler(salesOrders, calculations, resolver, unitOfWork);

        await handler.Handle(new DomainEventNotification<SalesOrderClosed>(new SalesOrderClosed(order.Id)), CancellationToken.None);

        resolver.Verify(r => r.ResolveAsync(
            It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<DateOnly>(), It.IsAny<CancellationToken>()), Times.Never);
        calculations.Verify(r => r.Add(It.IsAny<ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation>()), Times.Never);
    }
}
