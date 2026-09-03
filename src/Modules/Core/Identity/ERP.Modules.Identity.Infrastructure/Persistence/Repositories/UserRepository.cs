using ERP.Modules.Identity.Domain.Users;
using Microsoft.EntityFrameworkCore;
using ERP.BuildingBlocks.Persistence;

namespace ERP.Modules.Identity.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(IdentityDbContext dbContext) : EfRepository<User, Guid>(dbContext), IUserRepository
{
    public async Task<User?> GetByUserNameAsync(Guid tenantId, string userName, CancellationToken cancellationToken = default) =>
        await dbContext.Users.FirstOrDefaultAsync(
            u => u.TenantId == tenantId && u.UserName == userName,
            cancellationToken);

    public Task<bool> UserNameExistsAsync(Guid tenantId, string userName, CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(u => u.TenantId == tenantId && u.UserName == userName, cancellationToken);

    public Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(u => u.Email.Value == email, cancellationToken);

    public async Task<User?> GetBySessionRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default) =>
        await dbContext.Users.FirstOrDefaultAsync(
            u => u.Sessions.Any(s => s.RefreshTokenHash == refreshTokenHash),
            cancellationToken);

}
