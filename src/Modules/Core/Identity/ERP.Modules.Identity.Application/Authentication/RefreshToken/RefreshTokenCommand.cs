using ERP.BuildingBlocks.Application.Commands;

namespace ERP.Modules.Identity.Application.Authentication.RefreshToken;

public sealed record RefreshTokenCommand(string RefreshToken) : ICommand<AuthenticationResult>;
