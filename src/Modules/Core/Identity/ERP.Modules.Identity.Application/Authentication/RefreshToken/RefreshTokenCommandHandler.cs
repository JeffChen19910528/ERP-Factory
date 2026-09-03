using ERP.Modules.Identity.Application.Contracts;
using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Identity.Application.Authentication.RefreshToken;

/// <summary>Rotates the refresh token: the previous session is revoked and a new one is issued.</summary>
public sealed class RefreshTokenCommandHandler(
    IUserRepository userRepository,
    IAuthTokenIssuer tokenIssuer,
    IUserPermissionResolver permissionResolver,
    IUnitOfWork unitOfWork) : IRequestHandler<RefreshTokenCommand, AuthenticationResult>
{
    public async Task<AuthenticationResult> Handle(RefreshTokenCommand request, CancellationToken cancellationToken)
    {
        var hash = tokenIssuer.HashRefreshToken(request.RefreshToken);

        var user = await userRepository.GetBySessionRefreshTokenHashAsync(hash, cancellationToken)
            ?? throw new DomainException("INVALID_REFRESH_TOKEN", "Refresh token is invalid or expired.");

        if (!user.CanLogIn())
        {
            throw new BusinessRuleViolationException("USER_CANNOT_LOGIN", $"User is in {user.Status} status and cannot log in.");
        }

        var session = user.FindActiveSession(hash)
            ?? throw new DomainException("INVALID_REFRESH_TOKEN", "Refresh token is invalid or expired.");

        user.RevokeSession(session.Id);

        var permissions = await permissionResolver.ResolveAsync(
            user.Roles.Select(r => r.RoleId).ToArray(),
            cancellationToken);

        var defaultCompanyId = user.Companies.FirstOrDefault(c => c.IsDefault)?.CompanyId;
        var tokens = tokenIssuer.IssueTokens(user.Id, user.UserName, user.TenantId, defaultCompanyId, permissions);

        user.IssueSession(tokenIssuer.HashRefreshToken(tokens.RefreshToken), tokens.RefreshTokenExpiresAt);

        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthenticationResult(
            user.Id,
            tokens.AccessToken,
            tokens.AccessTokenExpiresAt,
            tokens.RefreshToken,
            tokens.RefreshTokenExpiresAt);
    }
}
