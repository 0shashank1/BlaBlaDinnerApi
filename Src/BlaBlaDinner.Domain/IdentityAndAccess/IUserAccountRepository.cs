using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.IdentityAndAccess;

/// <summary>
/// Persistence port for the UserAccount aggregate. Declared in the domain layer; implemented by
/// infrastructure. Save uses optimistic concurrency through <paramref name="expectedVersion"/>.
/// </summary>
public interface IUserAccountRepository
{
    UserId NextId();

    Task<UserAccount?> FindByIdAsync(UserId userId, CancellationToken cancellationToken = default);

    Task<UserAccount?> FindByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);

    Task<bool> ExistsByEmailAsync(EmailAddress email, CancellationToken cancellationToken = default);

    Task SaveAsync(UserAccount account, int expectedVersion, CancellationToken cancellationToken = default);
}
