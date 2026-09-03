using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;

namespace ERP.BuildingBlocks.Persistence;

/// <summary>
/// Default EF Core implementation of <see cref="IRepository{TAggregate,TId}"/>'s CRUD plumbing, shared across
/// modules so each module's repository only has to declare its own bespoke query methods. Any module whose
/// aggregate needs eager-loading, detached-entity handling, or other custom persistence behavior overrides the
/// relevant virtual member instead of reimplementing all four.
/// </summary>
public abstract class EfRepository<TAggregate, TId>(DbContext dbContext) : IRepository<TAggregate, TId>
    where TAggregate : AggregateRoot<TId>
    where TId : notnull
{
    protected DbContext DbContext { get; } = dbContext;

    protected DbSet<TAggregate> Set { get; } = dbContext.Set<TAggregate>();

    public virtual Task<TAggregate?> GetByIdAsync(TId id, CancellationToken cancellationToken = default) =>
        Set.FirstOrDefaultAsync(x => x.Id.Equals(id), cancellationToken);

    public virtual void Add(TAggregate aggregate) => Set.Add(aggregate);

    public virtual void Update(TAggregate aggregate) => Set.Update(aggregate);

    public virtual void Remove(TAggregate aggregate) => Set.Remove(aggregate);
}
