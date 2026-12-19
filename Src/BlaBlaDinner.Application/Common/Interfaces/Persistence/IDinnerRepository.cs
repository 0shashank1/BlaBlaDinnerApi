using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using DinnerRoot = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>
/// Persistence port for the Dinner aggregate. Implemented by infrastructure.
/// Save uses optimistic concurrency through <paramref name="expectedVersion"/>.
/// </summary>
public interface IDinnerRepository
{
    DinnerId NextId();

    Task<DinnerRoot?> FindByIdAsync(DinnerId dinnerId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DinnerRoot>> ListByHostAsync(HostId hostId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DinnerRoot>> ListPublishedAsync(CancellationToken cancellationToken = default);

    Task AddAsync(DinnerRoot dinner, CancellationToken cancellationToken = default);

    Task SaveAsync(DinnerRoot dinner, int expectedVersion, CancellationToken cancellationToken = default);

    /// <summary>Timer query: published dinners whose end time is before the given instant.</summary>
    Task<IReadOnlyList<DinnerRoot>> FindPublishedEndingBeforeAsync(
        DateTime endBeforeUtc,
        CancellationToken cancellationToken = default);
}
