using ERP.BuildingBlocks.Api.Responses;
using ERP.Modules.Notification.Api.Contracts;
using ERP.Modules.Notification.Application.Notifications.Commands.RetryFailedNotifications;
using ERP.Modules.Notification.Application.Notifications.Commands.SendNotification;
using ERP.Modules.Notification.Application.Notifications.Dtos;
using ERP.Modules.Notification.Application.Notifications.Queries.GetNotificationById;
using ERP.SharedKernel.Context;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using ERP.Modules.Notification.Api.Authorization;
using ERP.BuildingBlocks.Api;

namespace ERP.Modules.Notification.Api.Controllers;

[Route("api/v1/core/notifications")]
public sealed class NotificationsController(ISender sender, ICurrentUserContext currentUser) : ApiControllerBase
{
    [HttpGet("{id:guid}")]
    [Authorize(Policy = NotificationPermissions.NotificationRead)]
    [ProducesResponseType(typeof(ApiResponse<NotificationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await sender.Send(new GetNotificationByIdQuery(id), cancellationToken);
        return Success(result);
    }

    [HttpPost]
    [Authorize(Policy = NotificationPermissions.NotificationSend)]
    [ProducesResponseType(typeof(ApiResponse<Guid>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Send(SendNotificationRequest request, CancellationToken cancellationToken)
    {
        var id = await sender.Send(
            new SendNotificationCommand(currentUser.TenantId, request.Recipient, request.Channel, request.Subject, request.Body),
            cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id }, ApiResponse<Guid>.Ok(id));
    }

    /// <summary>
    /// Manually triggers the retry sweep. A scheduled background job should call the same
    /// RetryFailedNotificationsCommand instead of relying on this endpoint (see module README).
    /// </summary>
    [HttpPost("retry")]
    [Authorize(Policy = NotificationPermissions.NotificationAdmin)]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<IActionResult> RetryFailed(CancellationToken cancellationToken)
    {
        var succeeded = await sender.Send(new RetryFailedNotificationsCommand(), cancellationToken);
        return Success(succeeded);
    }
}
