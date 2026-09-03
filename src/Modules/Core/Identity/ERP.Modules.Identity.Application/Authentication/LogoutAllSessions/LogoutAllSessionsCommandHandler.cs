using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Identity.Application.Authentication.LogoutAllSessions;

/// <summary>
/// Revokes every active session for the authenticated caller - the account-compromise "log out
/// everywhere" response (docs/specifications/usecases/core/TokenRevocation.md Business Rule 1/3).
/// Does not touch the caller's own already-issued access token, which remains stateless and valid for
/// its own remaining lifetime (Constraints).
/// </summary>
public sealed class LogoutAllSessionsCommandHandler(
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<LogoutAllSessionsCommand>
{
    public async Task Handle(LogoutAllSessionsCommand request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(currentUser.UserId, cancellationToken)
            ?? throw new EntityNotFoundException("User", currentUser.UserId);

        user.RevokeAllSessions();

        userRepository.Update(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
