using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Notification.Application.Notifications.Dtos;
using ERP.Modules.Notification.Application.Notifications.Mapping;
using ERP.Modules.Notification.Domain.Notifications;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Notification.Application.Notifications.Queries.GetNotificationById;

public sealed record GetNotificationByIdQuery(Guid NotificationId) : IQuery<NotificationDto>;

public sealed class GetNotificationByIdQueryHandler(INotificationRepository repository)
    : IRequestHandler<GetNotificationByIdQuery, NotificationDto>
{
    public async Task<NotificationDto> Handle(GetNotificationByIdQuery request, CancellationToken cancellationToken)
    {
        var notification = await repository.GetByIdAsync(request.NotificationId, cancellationToken)
            ?? throw new EntityNotFoundException("Notification", request.NotificationId);

        return notification.ToDto();
    }
}
