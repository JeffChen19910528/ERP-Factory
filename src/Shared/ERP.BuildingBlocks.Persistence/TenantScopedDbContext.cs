using System.Linq.Expressions;
using ERP.SharedKernel.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ERP.BuildingBlocks.Persistence;

/// <summary>
/// Base class for every module DbContext. Enforces tenant isolation (database-standard.md: "cross-tenant access
/// is prohibited") centrally instead of trusting each of the hundreds of handlers/repositories to remember a
/// <c>TenantId</c> predicate: without it, any authenticated user could read or modify another tenant's rows by id (BOLA/IDOR).
///
/// <see cref="ApplyTenantIsolation"/> adds a global query filter to every root entity that has a <c>Guid TenantId</c>
/// property, AND-ed with any filter the entity already declares (e.g. the soft-delete filter). The filter is
/// parameterized per DbContext instance, so one cached EF model serves every tenant.
///
/// With no authenticated tenant (anonymous login/refresh endpoints, Hangfire/system jobs, unit tests that build
/// a context without a user) <see cref="CurrentTenantId"/> is <see cref="Guid.Empty"/> and the filter is a no-op -
/// those paths already pass their tenant explicitly or are trusted system code.
/// </summary>
public abstract class TenantScopedDbContext(DbContextOptions options, ICurrentUserContext? currentUser) : DbContext(options)
{
    private const string TenantIdPropertyName = "TenantId";

    /// <summary>Evaluated by EF per query execution (not baked into the cached model).</summary>
    public Guid CurrentTenantId => currentUser is { IsAuthenticated: true } ? currentUser.TenantId : Guid.Empty;

    protected void ApplyTenantIsolation(ModelBuilder modelBuilder)
    {
        foreach (var entityType in modelBuilder.Model.GetEntityTypes().ToList())
        {
            if (entityType.BaseType is not null || entityType.IsOwned())
            {
                continue;
            }

            var tenantProperty = entityType.FindProperty(TenantIdPropertyName);
            if (tenantProperty is null || tenantProperty.ClrType != typeof(Guid))
            {
                continue;
            }

            var parameter = Expression.Parameter(entityType.ClrType, "e");
            var entityTenant = Expression.Call(
                typeof(EF), nameof(EF.Property), [typeof(Guid)], parameter, Expression.Constant(TenantIdPropertyName));

            // `this` is captured as a closure exactly like a hand-written HasQueryFilter lambda, which is what EF
            // recognises and re-binds to the executing context instance on every query.
            Expression<Func<Guid>> currentTenant = () => CurrentTenantId;
            var tenantMatches = Expression.OrElse(
                Expression.Equal(currentTenant.Body, Expression.Constant(Guid.Empty)),
                Expression.Equal(entityTenant, currentTenant.Body));

            var existing = entityType.GetQueryFilter();
            Expression body = tenantMatches;
            if (existing is not null)
            {
                var rebound = ReplacingParameter.Replace(existing.Body, existing.Parameters[0], parameter);
                body = Expression.AndAlso(rebound, tenantMatches);
            }

            modelBuilder.Entity(entityType.ClrType).HasQueryFilter(Expression.Lambda(body, parameter));
        }
    }

    private sealed class ReplacingParameter(ParameterExpression from, Expression to) : ExpressionVisitor
    {
        public static Expression Replace(Expression body, ParameterExpression from, Expression to) =>
            new ReplacingParameter(from, to).Visit(body);

        protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : base.VisitParameter(node);
    }
}
