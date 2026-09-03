using ERP.BuildingBlocks.Application.Events;
using ERP.SharedKernel.Domain;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace ERP.Modules.Identity.Infrastructure.Persistence;

/// <summary>
/// One Aggregate, one Transaction (module-boundary-standard.md). Commits IdentityDbContext and
/// dispatches domain events raised by tracked aggregates only after the transaction succeeds.
/// </summary>
public sealed class IdentityUnitOfWork(IdentityDbContext dbContext, IPublisher publisher) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var aggregatesWithEvents = dbContext.ChangeTracker.Entries<AggregateRoot<Guid>>()
            .Select(e => e.Entity)
            .Where(a => a.DomainEvents.Count > 0)
            .ToList();

        var result = await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var aggregate in aggregatesWithEvents)
        {
            var events = aggregate.DomainEvents.ToList();
            aggregate.ClearDomainEvents();

            foreach (var domainEvent in events)
            {
                var notificationType = typeof(DomainEventNotification<>).MakeGenericType(domainEvent.GetType());
                var notification = (INotification)Activator.CreateInstance(notificationType, domainEvent)!;
                await publisher.Publish(notification, cancellationToken);
            }
        }

        return result;
    }
}
