namespace ERP.Modules.Identity.Application.Authentication;

public sealed record AuthenticationResult(
    Guid UserId,
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAt,
    string RefreshToken,
    DateTimeOffset RefreshTokenExpiresAt);
