using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

public interface IUserRepository
{
    Task<UserAccount?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default);

    Task AddAsync(UserAccount user, CancellationToken cancellationToken = default);
}
