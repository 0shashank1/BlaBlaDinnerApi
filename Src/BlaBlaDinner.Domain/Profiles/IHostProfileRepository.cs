using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;

namespace BlaBlaDinner.Domain.Profiles;

/// <summary>Persistence port for the HostProfile aggregate.</summary>
public interface IHostProfileRepository
{
    Task<HostProfile?> FindByIdAsync(HostId hostId, CancellationToken cancellationToken = default);

    Task SaveAsync(HostProfile profile, int expectedVersion, CancellationToken cancellationToken = default);
}
