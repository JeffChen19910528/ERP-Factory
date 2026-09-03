using System.Reflection;
using ERP.BuildingBlocks.Application;
using ERP.Modules.Inventory.Application.Reservations.Services;
using ERP.Modules.Inventory.Domain.Reservations.Services;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.Modules.Inventory.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddInventoryApplication(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddSharedApplicationPipeline();
        });

        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<IStockAllocationStrategy, FifoFefoAllocationStrategy>();
        services.AddScoped<IReservationAllocationService, ReservationAllocationService>();

        return services;
    }
}
