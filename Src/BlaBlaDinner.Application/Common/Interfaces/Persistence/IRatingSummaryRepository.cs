using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>Persistence port for the RatingSummary aggregate.</summary>
public interface IRatingSummaryRepository
{
    Task<RatingSummary?> FindBySubjectAsync(
        SubjectRef subject,
        CancellationToken cancellationToken = default);

    Task AddAsync(RatingSummary summary, CancellationToken cancellationToken = default);

    Task SaveAsync(
        RatingSummary summary,
        int expectedVersion,
        CancellationToken cancellationToken = default);
}
