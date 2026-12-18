using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>Persistence port for the GuestProfile aggregate.</summary>
public interface IGuestProfileRepository
{
    Task<GuestProfile?> FindByIdAsync(GuestId guestId, CancellationToken cancellationToken = default);

    Task AddAsync(GuestProfile profile, CancellationToken cancellationToken = default);

    Task SaveAsync(GuestProfile profile, int expectedVersion, CancellationToken cancellationToken = default);
}
