using MassTransit;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RabbitMQ.Client;

namespace ERP.BuildingBlocks.Messaging;

/// <summary>
/// Composition-root extension for the RabbitMQ-backed event bus, matching the
/// <c>AddErpSecurity</c>/<c>AddErpCaching</c> naming convention used by every other shared building block.
/// This wires MassTransit + RabbitMQ and a RabbitMQ health check ("ready" tag). It does not migrate any
/// existing in-process MediatR notification onto the bus - see module READMEs for what remains in-process.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddErpMessaging(this IServiceCollection services, IConfiguration configuration)
    {
        var optionsSection = configuration.GetSection(RabbitMqOptions.SectionName);
        services.Configure<RabbitMqOptions>(optionsSection);
        var rabbitMqOptions = optionsSection.Get<RabbitMqOptions>() ?? new RabbitMqOptions();

        services.AddMassTransit(busConfigurator =>
        {
            busConfigurator.SetKebabCaseEndpointNameFormatter();

            busConfigurator.UsingRabbitMq((context, factoryConfigurator) =>
            {
                factoryConfigurator.Host(rabbitMqOptions.Host, rabbitMqOptions.Port, rabbitMqOptions.VirtualHost, hostConfigurator =>
                {
                    hostConfigurator.Username(rabbitMqOptions.Username);
                    hostConfigurator.Password(rabbitMqOptions.Password);
                });

                factoryConfigurator.ConfigureEndpoints(context);
            });
        });

        services.AddScoped<IIntegrationEventPublisher, MassTransitIntegrationEventPublisher>();

        services.AddSingleton(sp => CreateHealthCheckConnectionFactory(rabbitMqOptions));

        services.AddHealthChecks()
            .AddRabbitMQ(
                sp => sp.GetRequiredService<Lazy<Task<IConnection>>>().Value,
                name: "rabbitmq",
                tags: ["ready", "messaging"]);

        return services;
    }

    private static Lazy<Task<IConnection>> CreateHealthCheckConnectionFactory(RabbitMqOptions options) =>
        new(() =>
        {
            var factory = new ConnectionFactory
            {
                HostName = options.Host,
                VirtualHost = options.VirtualHost,
                Port = options.Port,
                UserName = options.Username,
                Password = options.Password
            };

            return factory.CreateConnectionAsync();
        });
}
