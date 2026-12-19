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

    /// <summary>Keyset page of reviews for a subject, newest first.</summary>
    Task<IReadOnlyList<Review>> ListBySubjectAsync(
        SubjectRef subject,
        ReviewStatus status,
        int limit,
        DateTime? cursorSubmittedAtUtc,
        CancellationToken cancellationToken = default);

    Task AddAsync(Review review, CancellationToken cancellationToken = default);

    Task SaveAsync(Review review, int expectedVersion, CancellationToken cancellationToken = default);
}
