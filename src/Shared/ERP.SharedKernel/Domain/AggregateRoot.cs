namespace ERP.SharedKernel.Domain;

/// <summary>
/// Base type for every Aggregate Root in the platform.
/// Concrete aggregates must additionally declare their own Status enum property -
/// status is intentionally not modeled here because valid states differ per aggregate.
/// </summary>
public abstract class AggregateRoot<TId> : Entity<TId>
    where TId : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public DateTimeOffset CreatedAt { get; protected set; }

    public Guid CreatedBy { get; protected set; }

    public DateTimeOffset? UpdatedAt { get; protected set; }

    public Guid? UpdatedBy { get; protected set; }

    public DateTimeOffset? DeletedAt { get; protected set; }

    public Guid? DeletedBy { get; protected set; }

    public bool IsDeleted => DeletedAt.HasValue;

    /// <summary>SQL Server rowversion column mapped as a concurrency token.</summary>
    public byte[] RowVersion { get; protected set; } = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected AggregateRoot()
    {
    }

    protected AggregateRoot(TId id)
        : base(id)
    {
    }

    protected void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();

    protected void MarkCreated(Guid createdBy, DateTimeOffset? at = null)
    {
        CreatedAt = at ?? DateTimeOffset.UtcNow;
        CreatedBy = createdBy;
    }

    protected void MarkUpdated(Guid updatedBy, DateTimeOffset? at = null)
    {
        UpdatedAt = at ?? DateTimeOffset.UtcNow;
        UpdatedBy = updatedBy;
    }

    protected void MarkDeleted(Guid deletedBy, DateTimeOffset? at = null)
    {
        DeletedAt = at ?? DateTimeOffset.UtcNow;
        DeletedBy = deletedBy;
    }
}
