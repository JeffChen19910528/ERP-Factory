namespace ERP.SharedKernel.Domain;

/// <summary>
/// Repositories only access persistence and only return Aggregate Roots.
/// Repositories never implement business rules (coding-standard.md).
/// </summary>
public interface IRepository<TAggregate, in TId>
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    Task<TAggregate?> GetByIdAsync(TId id, CancellationToken cancellationToken = default);

    void Add(TAggregate aggregate);

    void Update(TAggregate aggregate);

    void Remove(TAggregate aggregate);
}
