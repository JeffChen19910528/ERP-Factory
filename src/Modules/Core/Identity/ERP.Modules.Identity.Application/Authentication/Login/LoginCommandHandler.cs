using ERP.Modules.Identity.Application.Contracts;
using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;
using Microsoft.Extensions.Options;

namespace ERP.Modules.Identity.Application.Authentication.Login;

/// <summary>
/// Preconditions per specifications/core/User.md: Inactive/Locked/Deleted users cannot log in.
/// Never reveal whether the username or the password was wrong (OWASP - avoid user enumeration).
/// Also enforces the account-lockout mechanism per docs/specifications/usecases/core/AccountLockout.md -
/// structurally independent of the admin-invoked Lock/Unlock (Status-based) mechanism.
/// </summary>
public sealed class LoginCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IAuthTokenIssuer tokenIssuer,
    IUserPermissionResolver permissionResolver,
    IUnitOfWork unitOfWork,
    IOptions<AccountLockoutOptions> accountLockoutOptions) : IRequestHandler<LoginCommand, AuthenticationResult>
{
    public async Task<AuthenticationResult> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByUserNameAsync(request.TenantId, request.UserName, cancellationToken);

        // Checked before password verification (account-lockout spec Business Rule 4) - short-circuits
        // without ever calling passwordHasher.Verify, avoiding wasted Argon2id work (deliberately
        // expensive) against an account that cannot succeed anyway regardless of the password supplied.
        if (user is not null && user.IsLockedOut())
        {
            throw new DomainException("ACCOUNT_TEMPORARILY_LOCKED", "This account is temporarily locked due to repeated failed login attempts. Try again later.");
        }

        if (user is null)
        {
            // Equalize response time with the "user exists, wrong password" path: without this the missing-user
            // branch skips the (deliberately expensive) Argon2id work and a timing probe can enumerate usernames.
            _ = passwordHasher.Hash(request.Password);
        }

        if (user is null || !user.VerifyPassword(request.Password, passwordHasher))
        {
            // A failed attempt must be persisted even though the request ultimately throws (account-lockout
            // spec Business Rule 5), otherwise every failed attempt would be silently lost and lockout
            // could never trigger. A nonexistent username has no aggregate to record against, so it still
            // throws the exact same error with no new behavior (Business Rule 6 - no new enumeration signal).
            if (user is not null)
            {
                var options = accountLockoutOptions.Value;
                user.RecordFailedLoginAttempt(options.MaxFailedAttempts, TimeSpan.FromMinutes(options.LockoutDurationMinutes));
                userRepository.Update(user);
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            throw new DomainException("INVALID_CREDENTIALS", "Username or password is incorrect.");
        }

        if (!user.CanLogIn())
        {
            throw new BusinessRuleViolationException("USER_CANNOT_LOGIN", $"User is in {user.Status} status and cannot log in.");
        }

        var permissions = await permissionResolver.ResolveAsync(
            user.Roles.Select(r => r.RoleId).ToArray(),
            cancellationToken);

        var defaultCompanyId = user.Companies.FirstOrDefault(c => c.IsDefault)?.CompanyId;

        var tokens = tokenIssuer.IssueTokens(user.Id, user.UserName, user.TenantId, defaultCompanyId, permissions);

        user.IssueSession(tokenIssuer.HashRefreshToken(tokens.RefreshToken), tokens.RefreshTokenExpiresAt);
        user.RecordLogin();

        // Transparent format/parameter upgrade (e.g. legacy PBKDF2 -> Argon2id) - saved in the same
        // transaction as the login itself, never a forced reset (security-standard.md).
        if (passwordHasher.NeedsRehash(user.PasswordHash))
        {
            user.RehashPassword(passwordHasher.Hash(request.Password), user.Id);
        }

        // `user` was loaded through this same (scoped) unit of work's repository, so EF Core is
        // already tracking every mutation above (including the new UserSession from IssueSession).
        // Do NOT call userRepository.Update(user) here: forcing the tracker's Update-graph algorithm
        // over an aggregate that already has a *new* child with a client-generated Guid key
        // (UserSession.Id) makes EF treat that child as Modified instead of Added, producing an
        // UPDATE statement for a row that does not exist yet and failing with a spurious
        // DbUpdateConcurrencyException. SaveChangesAsync alone correctly detects and persists both
        // the modified User and the newly added UserSession.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new AuthenticationResult(
            user.Id,
            tokens.AccessToken,
            tokens.AccessTokenExpiresAt,
            tokens.RefreshToken,
            tokens.RefreshTokenExpiresAt);
    }
}
