using ERP.BuildingBlocks.Application.Events;
using ERP.BuildingBlocks.Application.Notifications;
using ERP.Modules.Reporting.Domain.ReportExecutions.Events;
using MediatR;

namespace ERP.Modules.Reporting.Application.ReportExecutions.EventHandlers;

/// <summary>
/// Notifies the requester only for background/scheduled executions (IsScheduled == true covers both
/// Hangfire-queued RunReportAsyncCommand runs and ReportSchedule-triggered runs) - never for a synchronous
/// RunReportCommand, which returns its bytes directly to the caller and has no NotificationRecipient.
/// </summary>
public sealed class ReportExecutionCompletedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<ReportExecutionCompleted>>
{
    public Task Handle(DomainEventNotification<ReportExecutionCompleted> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        if (!domainEvent.IsScheduled || string.IsNullOrWhiteSpace(domainEvent.NotificationRecipient))
        {
            return Task.CompletedTask;
        }

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.NotificationRecipient,
                "Email",
                "Report execution completed",
                $"Your report execution {domainEvent.ReportExecutionId} has completed and its result is ready to download."),
            cancellationToken);
    }
}

public sealed class ReportExecutionFailedNotificationHandler(IPublisher publisher)
    : INotificationHandler<DomainEventNotification<ReportExecutionFailed>>
{
    public Task Handle(DomainEventNotification<ReportExecutionFailed> notification, CancellationToken cancellationToken)
    {
        var domainEvent = notification.DomainEvent;
        if (!domainEvent.IsScheduled || string.IsNullOrWhiteSpace(domainEvent.NotificationRecipient))
        {
            return Task.CompletedTask;
        }

        return publisher.Publish(
            new NotificationRequested(
                domainEvent.TenantId,
                domainEvent.NotificationRecipient,
                "Email",
                "Report execution failed",
                $"Your report execution {domainEvent.ReportExecutionId} failed: {domainEvent.ErrorMessage}"),
            cancellationToken);
    }
}
