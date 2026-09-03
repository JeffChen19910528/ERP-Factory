using ERP.SharedKernel.Domain;

namespace ERP.Modules.Identity.Domain.Users;

public interface IUserRepository : IRepository<User, Guid>
{
    Task<User?> GetByUserNameAsync(Guid tenantId, string userName, CancellationToken cancellationToken = default);

    Task<bool> UserNameExistsAsync(Guid tenantId, string userName, CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default);

    Task<User?> GetBySessionRefreshTokenHashAsync(string refreshTokenHash, CancellationToken cancellationToken = default);
}
