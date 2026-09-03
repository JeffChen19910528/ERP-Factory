using ERP.SharedKernel.Domain;
using MediatR;

namespace ERP.BuildingBlocks.Application.Events;

/// <summary>
/// Adapts a pure-domain <see cref="IDomainEvent"/> (SharedKernel has no MediatR dependency by design)
/// into a MediatR notification so Infrastructure's UnitOfWork can dispatch it after commit.
/// </summary>
public sealed record DomainEventNotification<TEvent>(TEvent DomainEvent) : INotification
    where TEvent : IDomainEvent;
