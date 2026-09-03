using ERP.BuildingBlocks.Application.Auditing;
using ERP.SharedKernel.Context;
using MediatR;

namespace ERP.BuildingBlocks.Application.Behaviors;

/// <summary>
/// After a successful <see cref="IAuditableCommand"/>, publishes <see cref="AuditEntryRequested"/>.
/// Never logs passwords/tokens - only the command's declared metadata (security-standard.md).
/// </summary>
public class AuditBehavior<TRequest, TResponse>(IPublisher publisher, ICurrentUserContext currentUser)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var response = await next(cancellationToken);

        if (request is IAuditableCommand auditable)
        {
            await publisher.Publish(
                new AuditEntryRequested(
                    currentUser.TenantId,
                    currentUser.CompanyId,
                    currentUser.UserId,
                    currentUser.UserName,
                    auditable.ModuleName,
                    auditable.EntityName,
                    auditable.EntityId,
                    auditable.Action,
                    DateTimeOffset.UtcNow),
                cancellationToken);
        }

        return response;
    }
}
