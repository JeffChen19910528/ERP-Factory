using ERP.Modules.Identity.Application.Contracts;
using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Identity.Application.Authentication.Logout;

/// <summary>
/// Revokes a single session for the authenticated caller. Per
/// docs/specifications/usecases/core/TokenRevocation.md Business Rule 2, an unknown or already-revoked
/// refresh token is a successful no-op - never an error - since logging out of a session that no longer
/// exists is not a failure from the caller's own point of view.
/// </summary>
public sealed class LogoutCommandHandler(
    IUserRepository userRepository,
    IAuthTokenIssuer tokenIssuer,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<LogoutCommand>
{
    public async Task Handle(LogoutCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new EntityNotFoundException("User", currentUser.UserId);

        var hash = tokenIssuer.HashRefreshToken(request.RefreshToken);
        var session = user.FindActiveSession(hash);

        if (session is null)
        {
            // Unknown/already-revoked token - successful no-op (TokenRevocation.md Business Rule 2).
            return;
        }

        user.RevokeSession(session.Id);
        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
