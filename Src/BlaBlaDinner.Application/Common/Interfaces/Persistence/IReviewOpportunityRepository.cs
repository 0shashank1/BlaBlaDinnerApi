using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>Persistence port for the ReviewOpportunity aggregate.</summary>
public interface IReviewOpportunityRepository
{
    Task<ReviewOpportunity?> FindByBookingIdAsync(
        BookingId bookingId, CancellationToken cancellationToken = default);

    /// <summary>All opportunities that grant at least one slot to a reviewer.</summary>
    Task<IReadOnlyList<ReviewOpportunity>> ListByReviewerAsync(
        Guid reviewerId, CancellationToken cancellationToken = default);

    /// <summary>Timer P17: opportunities whose window has closed.</summary>
    Task<IReadOnlyList<ReviewOpportunity>> FindOpenClosingBeforeAsync(
        DateTime closesBeforeUtc,
        CancellationToken cancellationToken = default);

    Task AddAsync(ReviewOpportunity opportunity, CancellationToken cancellationToken = default);

    Task SaveAsync(
        ReviewOpportunity opportunity,
        int expectedVersion,
        CancellationToken cancellationToken = default);
}
