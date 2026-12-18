using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>Persistence port for the HostProfile aggregate.</summary>
public interface IHostProfileRepository
{
    Task<HostProfile?> FindByIdAsync(HostId hostId, CancellationToken cancellationToken = default);

    Task AddAsync(HostProfile profile, CancellationToken cancellationToken = default);

    Task SaveAsync(HostProfile profile, int expectedVersion, CancellationToken cancellationToken = default);
}
