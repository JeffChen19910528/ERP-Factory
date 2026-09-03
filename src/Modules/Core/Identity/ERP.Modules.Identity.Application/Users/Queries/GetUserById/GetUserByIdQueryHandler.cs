using ERP.Modules.Identity.Application.Users.Dtos;
using ERP.Modules.Identity.Application.Users.Mapping;
using ERP.Modules.Identity.Domain.Users;
using ERP.SharedKernel.Exceptions;
using MediatR;

namespace ERP.Modules.Identity.Application.Users.Queries.GetUserById;

public sealed class GetUserByIdQueryHandler(IUserRepository userRepository)
    : IRequestHandler<GetUserByIdQuery, UserDto>
{
    public async Task<UserDto> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await userRepository.GetByIdAsync(request.UserId, cancellationToken)
            ?? throw new EntityNotFoundException("User", request.UserId);

        return user.ToDto();
    }
}
