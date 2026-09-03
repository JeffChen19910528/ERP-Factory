namespace ERP.BuildingBlocks.Caching;

/// <summary>
/// Redis connection settings, bound from the "Redis" configuration section. Follows the same
/// "labeled placeholder, never commit a real secret" convention as <c>Jwt:SigningKey</c> in appsettings.json.
/// </summary>
public sealed class RedisOptions
{
    public const string SectionName = "Redis";

    /// <summary>StackExchange.Redis connection string, e.g. "localhost:6379,password=...".</summary>
    public string Configuration { get; init; } = "localhost:6379";

    /// <summary>Key prefix applied to every cache entry written through <c>IDistributedCache</c>, so multiple
    /// applications/tenants sharing one Redis instance never collide.</summary>
    public string InstanceName { get; init; } = "ErpFactory:";
}
