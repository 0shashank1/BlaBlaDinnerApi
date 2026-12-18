using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>
/// Persistence port for the UserAccount aggregate. Implemented by infrastructure.
/// Save uses optimistic concurrency through <paramref name="expectedVersion"/>.
/// </summary>
public interface IUserAccountRepository
{
    UserId NextId();

    Task<UserAccount?> FindByIdAsync(UserId userId, CancellationToken cancellationToken = default);

    Task<UserAccount?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);

    Task AddAsync(UserAccount account, CancellationToken cancellationToken = default);

    Task SaveAsync(UserAccount account, int expectedVersion, CancellationToken cancellationToken = default);
}
