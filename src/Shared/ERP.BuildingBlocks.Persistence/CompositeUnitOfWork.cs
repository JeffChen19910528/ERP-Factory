using ERP.SharedKernel.Domain;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.BuildingBlocks.Persistence;

/// <summary>
/// Composition-root fix for the modular monolith: every module registers its own <see cref="IUnitOfWork"/>
/// (bound to that module's DbContext), but a DI container only ever hands out the LAST registration for a plain
/// <c>IUnitOfWork</c> dependency. Without this type, every module except the last-registered one would call
/// <c>SaveChangesAsync</c> on somebody else's DbContext and silently lose its writes.
///
/// The composite commits every module unit of work of the current scope in registration order, so a handler's
/// <c>unitOfWork.SaveChangesAsync()</c> persists the changes of whichever module context it touched
/// (contexts with no tracked changes cost nothing but an in-memory change-detection pass).
/// Each module's own unit of work still dispatches its domain events after its commit.
/// Contexts are committed one after another (no distributed transaction), mirroring the existing
/// cross-module consistency model (integration events/handlers), not a global ACID boundary.
/// </summary>
public sealed class CompositeUnitOfWork(IServiceProvider serviceProvider, IReadOnlyList<Type> moduleUnitOfWorkTypes) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        var total = 0;

        foreach (var type in moduleUnitOfWorkTypes)
        {
            var moduleUnitOfWork = (IUnitOfWork)serviceProvider.GetRequiredService(type);
            total += await moduleUnitOfWork.SaveChangesAsync(cancellationToken);
        }

        return total;
    }
}

public static class CompositeUnitOfWorkServiceCollectionExtensions
{
    /// <summary>Call once, AFTER every module has been registered: replaces the competing per-module
    /// <see cref="IUnitOfWork"/> registrations with one <see cref="CompositeUnitOfWork"/>.</summary>
    public static IServiceCollection AddCompositeUnitOfWork(this IServiceCollection services)
    {
        var moduleRegistrations = services
            .Where(d => d.ServiceType == typeof(IUnitOfWork) && d.ImplementationType is not null)
            .ToList();

        if (moduleRegistrations.Count == 0)
        {
            return services;
        }

        var types = new List<Type>();
        foreach (var registration in moduleRegistrations)
        {
            services.Remove(registration);
            services.AddScoped(registration.ImplementationType!);
            types.Add(registration.ImplementationType!);
        }

        services.AddScoped<IUnitOfWork>(sp => new CompositeUnitOfWork(sp, types));
        return services;
    }
}
