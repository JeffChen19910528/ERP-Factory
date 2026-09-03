using ERP.BuildingBlocks.Application.Auditing;
using ERP.BuildingBlocks.Application.Commands;
using ERP.Modules.Notification.Application.Notifications.Contracts;
using ERP.Modules.Notification.Domain.Notifications;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;

namespace ERP.Modules.Notification.Application.Notifications.Commands.SendNotification;

public sealed record SendNotificationCommand(Guid TenantId, string Recipient, NotificationChannel Channel, string Subject, string Body)
    : ICommand<Guid>, IAuditableCommand
{
    public string ModuleName => "Notification";
    public string EntityName => "Notification";
    public string Action => "Send";
    public string? EntityId => null;
}

public sealed class SendNotificationCommandValidator : AbstractValidator<SendNotificationCommand>
{
    public SendNotificationCommandValidator()
    {
        RuleFor(x => x.TenantId).NotEmpty();
        RuleFor(x => x.Recipient).NotEmpty();
        RuleFor(x => x.Body).NotEmpty();
        RuleFor(x => x.Channel).IsInEnum();
    }
}

/// <summary>
/// Creates the Notification record and attempts immediate dispatch. Failure never throws back to the
/// caller (api-standard.md: "Notification Failure -> Retry Async") - it is recorded on the aggregate
/// and picked up later by the retry sweep.
/// </summary>
public sealed class SendNotificationCommandHandler(
    INotificationRepository repository,
    INotificationDispatcher dispatcher,
    IUnitOfWork unitOfWork,
    ILogger<SendNotificationCommandHandler> logger) : IRequestHandler<SendNotificationCommand, Guid>
{
    public async Task<Guid> Handle(SendNotificationCommand request, CancellationToken cancellationToken)
    {
        var notification = Domain.Notifications.Notification.Create(
            request.TenantId, request.Recipient, request.Channel, request.Subject, request.Body, Guid.Empty);

        repository.Add(notification);

        try
        {
            await dispatcher.DispatchAsync(notification, cancellationToken);
            notification.MarkSent();
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Notification {NotificationId} dispatch failed on first attempt", notification.Id);
            notification.MarkFailed(ex.Message);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return notification.Id;
    }
}
