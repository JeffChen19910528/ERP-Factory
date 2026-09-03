using ERP.Modules.RfDevice.Application.Common.Ports;
using ERP.Modules.RfDevice.Application.Devices.Queries.SearchDevices;
using ERP.Modules.RfDevice.Application.Sessions.Queries.SearchDeviceSessions;
using ERP.Modules.RfDevice.Application.ScanCommands.Queries.SearchScanCommands;
using ERP.Modules.RfDevice.Infrastructure.ExternalServices;
using ERP.Modules.RfDevice.Infrastructure.Persistence;
using ERP.Modules.RfDevice.Infrastructure.Persistence.ReadStores;
using ERP.Modules.RfDevice.Infrastructure.Persistence.Repositories;
using ERP.SharedKernel.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using IRfDeviceRepository = global::ERP.Modules.RfDevice.Domain.Devices.IRfDeviceRepository;
using IRfDeviceSessionRepository = global::ERP.Modules.RfDevice.Domain.Sessions.IRfDeviceSessionRepository;
using IRfScanCommandRepository = global::ERP.Modules.RfDevice.Domain.ScanCommands.IRfScanCommandRepository;

namespace ERP.Modules.RfDevice.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddRfDeviceInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<RfDeviceDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("RfDevice") ?? configuration.GetConnectionString("Default"),
                sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "rf_device")));

        services.AddScoped<IUnitOfWork, RfDeviceUnitOfWork>();

        services.AddScoped<IRfDeviceRepository, RfDeviceRepository>();
        services.AddScoped<IRfDeviceSearchReadStore, RfDeviceSearchReadStore>();

        services.AddScoped<IRfDeviceSessionRepository, RfDeviceSessionRepository>();
        services.AddScoped<IRfDeviceSessionSearchReadStore, RfDeviceSessionSearchReadStore>();

        services.AddScoped<IRfScanCommandRepository, RfScanCommandRepository>();
        services.AddScoped<IRfScanCommandSearchReadStore, RfScanCommandSearchReadStore>();

        // Named explicitly: AddHttpClient<TClient,TImpl> keys registrations by type name only (ignoring
        // namespace) - the same class of collision every prior cross-module HTTP port in this platform
        // already documents.
        services.AddHttpClient<IBarcodeService, HttpBarcodeService>("RfDevice.IBarcodeService", (provider, client) =>
        {
            var baseUrl = configuration["InternalApi:BaseUrl"] ?? "http://localhost:5000";
            client.BaseAddress = new Uri(baseUrl);
        });

        return services;
    }
}
