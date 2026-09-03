using ERP.BuildingBlocks.Application.Queries;
using ERP.Modules.Identity.Application.Users.Dtos;

namespace ERP.Modules.Identity.Application.Users.Queries.GetUserById;

public sealed record GetUserByIdQuery(Guid UserId) : IQuery<UserDto>;
