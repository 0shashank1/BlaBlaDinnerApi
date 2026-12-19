using BlaBlaDinner.Application.Admin.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.HideReview;

/// <summary>
/// US-ADM-03: an admin hides a reported review. The score is removed from the derived
/// RatingSummary in the same unit of work (I-REV-9), using idempotent per-version keys.
/// </summary>
public class HideReviewCommandHandler(
    IUserAccountRepository userRepository,
    IReviewRepository reviewRepository,
    IRatingSummaryRepository ratingSummaryRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<HideReviewCommand, ErrorOr<Review>>
{
    public async Task<ErrorOr<Review>> Handle(
        HideReviewCommand request,
        CancellationToken cancellationToken)
    {
        var admin = await AdminGuard.RequireAdminAsync(
            userRepository, request.ActorUserId, cancellationToken);
        if (admin.IsError) return admin.Errors;

        var reviewId = ReviewId.Create(request.ReviewId);
        if (reviewId.IsError) return reviewId.Errors;

        var review = await reviewRepository.FindByIdAsync(reviewId.Value, cancellationToken);
        if (review is null)
        {
            return Errors.Common.NotFound("Review.NotFound", "Review was not found.");
        }

        var utcNow = dateTimeProvider.UtcNow;
        var wasHidden = review.Status == ReviewStatus.Hidden;
        var expectedVersion = review.Version;

        // A repeat call is a no-op in the aggregate. Skipping the projection as well keeps the
        // derived summary untouched (there is no new event to project) and avoids a spurious
        // distribution underflow when the summary has already removed this score.
        review.Hide(request.ActorUserId, utcNow, request.Reason);
        if (wasHidden)
        {
            return review;
        }

        await reviewRepository.SaveAsync(review, expectedVersion, cancellationToken);

        var projected = await RatingSummaryProjector.ApplyHideAsync(
            ratingSummaryRepository, review, utcNow, cancellationToken);
        if (projected.IsError) return projected.Errors;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return review;
    }
}
