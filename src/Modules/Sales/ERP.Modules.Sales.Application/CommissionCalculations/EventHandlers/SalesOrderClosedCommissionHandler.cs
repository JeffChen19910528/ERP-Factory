using ERP.BuildingBlocks.Application.Events;
using ERP.Modules.Sales.Application.CommissionPlans.Services;
using ERP.SharedKernel.Domain;
using MediatR;
using Microsoft.Extensions.Logging;
using CommissionCalculationAggregate = global::ERP.Modules.Sales.Domain.CommissionCalculations.CommissionCalculation;
using CommissionCalculationRepository = global::ERP.Modules.Sales.Domain.CommissionCalculations.ICommissionCalculationRepository;
using SalesOrderClosed = global::ERP.Modules.Sales.Domain.SalesOrders.Events.SalesOrderClosed;
using SalesOrderRepository = global::ERP.Modules.Sales.Domain.SalesOrders.ISalesOrderRepository;

namespace ERP.Modules.Sales.Application.CommissionCalculations.EventHandlers;

/// <summary>
/// Starts the Commission feature's own event-driven creation, mirroring
/// SalesOrderApprovedReservationHandler's own shape exactly (see that class's doc comment): re-fetches
/// the order because SalesOrderClosed itself only carries SalesOrderId, then asks
/// ICommissionResolver.ResolveAsync (Rule Engine, Category "Sales.Commission") whether any CommissionPlan
/// applies to this order's SalespersonId/TotalAmount.
///
/// Three cases end without a CommissionCalculation being created, and none of them are errors:
/// (1) the order has no SalespersonId at all (nothing to attribute commission to); (2) the resolver finds
/// no matching CommissionPlan (the expected "no commission earned" case per Commission.md's Business
/// Rules); (3) a CommissionCalculation already exists for this SalesOrderId (idempotency guard against
/// the domain event ever being delivered more than once for the same Close).
/// </summary>
public sealed class SalesOrderClosedCommissionHandler(
    SalesOrderRepository salesOrderRepository,
    CommissionCalculationRepository commissionCalculationRepository,
    ICommissionResolver commissionResolver,
    IUnitOfWork unitOfWork,
    ILogger<SalesOrderClosedCommissionHandler> logger) : INotificationHandler<DomainEventNotification<SalesOrderClosed>>
{
    /// <summary>System-attributed CreatedBy for a Calculation nobody directly asked for via an API call -
    /// mirrors QuotationWorkflowOutcomeHandler/InvoiceRequestWorkflowOutcomeHandler/
    /// SalesReturnWorkflowOutcomeHandler's own SystemActorId convention exactly.</summary>
    private static readonly Guid SystemActorId = Guid.Empty;

    public async Task Handle(DomainEventNotification<SalesOrderClosed> notification, CancellationToken cancellationToken)
    {
        var order = await salesOrderRepository.GetByIdAsync(notification.DomainEvent.SalesOrderId, cancellationToken);
        if (order is null)
        {
            return;
        }

        if (order.SalespersonId is not { } salespersonId)
        {
            logger.LogInformation(
                "Sales Order {SalesOrderId} closed with no SalespersonId - no commission calculation will be created.", order.Id);
            return;
        }

        var existing = await commissionCalculationRepository.GetBySalesOrderIdAsync(order.Id, cancellationToken);
        if (existing is not null)
        {
            return;
        }

        var resolution = await commissionResolver.ResolveAsync(
            order.CompanyId, salespersonId, salespersonCategory: null, order.TotalAmount, order.OrderDate, cancellationToken);

        if (resolution is null)
        {
            logger.LogInformation(
                "No commission plan matched Sales Order {SalesOrderId} / Salesperson {SalespersonId} - no commission calculation will be created.",
                order.Id, salespersonId);
            return;
        }

        var calculation = CommissionCalculationAggregate.Create(
            order.TenantId, order.CompanyId, order.Id, salespersonId, resolution.CommissionPlanId, order.TotalAmount,
            resolution.ComputedAmount, createdBy: SystemActorId);

        commissionCalculationRepository.Add(calculation);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
