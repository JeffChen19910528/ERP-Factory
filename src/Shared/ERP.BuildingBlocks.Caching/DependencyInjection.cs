using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ERP.BuildingBlocks.Caching;

/// <summary>
/// Composition-root extension for Redis-backed distributed caching, matching the
/// <c>AddErpSecurity</c>/<c>AddErpMessaging</c> naming convention used by every other shared building block.
/// Wires <see cref="Microsoft.Extensions.Caching.Distributed.IDistributedCache"/> (StackExchange.Redis) and a
/// Redis health check ("ready" tag). No module's queries have been changed to use this cache yet - it is new,
/// additive infrastructure available for future adoption.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddErpCaching(this IServiceCollection services, IConfiguration configuration)
    {
        var optionsSection = configuration.GetSection(RedisOptions.SectionName);
        services.Configure<RedisOptions>(optionsSection);
        var redisOptions = optionsSection.Get<RedisOptions>() ?? new RedisOptions();

        services.AddStackExchangeRedisCache(cacheOptions =>
        {
            cacheOptions.Configuration = redisOptions.Configuration;
            cacheOptions.InstanceName = redisOptions.InstanceName;
        });

        services.AddHealthChecks()
            .AddRedis(
                redisOptions.Configuration,
                name: "redis",
                tags: ["ready", "caching"]);

        return services;
    }
}
