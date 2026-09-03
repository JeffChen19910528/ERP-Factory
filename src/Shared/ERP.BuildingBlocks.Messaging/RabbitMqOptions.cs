namespace ERP.BuildingBlocks.Messaging;

/// <summary>
/// RabbitMQ connection settings, bound from the "RabbitMq" configuration section. Follows the same
/// "labeled placeholder, never commit a real secret" convention as <c>Jwt:SigningKey</c> in appsettings.json.
/// </summary>
public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public string Host { get; init; } = "localhost";

    public string VirtualHost { get; init; } = "/";

    public ushort Port { get; init; } = 5672;

    public string Username { get; init; } = "guest";

    public string Password { get; init; } = "REPLACE_WITH_A_SECRET_FROM_ENVIRONMENT_OR_SECRET_MANAGER";
}
