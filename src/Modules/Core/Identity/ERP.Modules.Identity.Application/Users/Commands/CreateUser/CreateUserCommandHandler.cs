using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Context;
using ERP.SharedKernel.Domain;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Identity.Application.Users.Commands.CreateUser;

public sealed class CreateUserCommandHandler(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IUnitOfWork unitOfWork,
    ICurrentUserContext currentUser) : IRequestHandler<CreateUserCommand, Guid>
{
    public async Task<Guid> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        if (await userRepository.UserNameExistsAsync(request.TenantId, request.UserName, cancellationToken))
        {
            throw new DomainException("USERNAME_TAKEN", $"Username '{request.UserName}' is already taken.");
        }

        if (await userRepository.EmailExistsAsync(request.Email, cancellationToken))
        {
            throw new DomainException("EMAIL_TAKEN", $"Email '{request.Email}' is already registered.");
        }

        var user = User.Create(
            request.TenantId,
            request.UserName,
            request.DisplayName,
            request.Email,
            request.Password,
            request.InitialCompanyId,
            request.InitialRoleId,
            passwordHasher,
            createdBy: currentUser.IsAuthenticated ? currentUser.UserId : Guid.Empty);

        userRepository.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return user.Id;
    }
}
