using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

/// <summary>Persistence port for the Review aggregate.</summary>
public interface IReviewRepository
{
    Task<Review?> FindByIdAsync(ReviewId reviewId, CancellationToken cancellationToken = default);

    /// <summary>I-REV-4: unique index on (bookingId, subject.type).</summary>
    Task<bool> ExistsByBookingAndSubjectAsync(
        BookingId bookingId,
        SubjectType subjectType,
        CancellationToken cancellationToken = default);

    Task SaveAsync(Review review, int expectedVersion, CancellationToken cancellationToken = default);
}
