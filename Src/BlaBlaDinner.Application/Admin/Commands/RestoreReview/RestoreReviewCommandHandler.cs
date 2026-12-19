using BlaBlaDinner.Application.Admin.Common;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.RestoreReview;

/// <summary>
/// US-ADM-04: restores a hidden review and adds its score back to the derived RatingSummary
/// in the same unit of work (I-REV-9). No request body is required.
/// </summary>
public class RestoreReviewCommandHandler(
    IUserAccountRepository userRepository,
    IReviewRepository reviewRepository,
    IRatingSummaryRepository ratingSummaryRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<RestoreReviewCommand, ErrorOr<Review>>
{
    public async Task<ErrorOr<Review>> Handle(
        RestoreReviewCommand request,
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
        var wasPublished = review.Status == ReviewStatus.Published;
        var expectedVersion = review.Version;

        review.Restore(request.ActorUserId, utcNow);
        if (wasPublished)
        {
            return review;
        }

        await reviewRepository.SaveAsync(review, expectedVersion, cancellationToken);

        var projected = await RatingSummaryProjector.ApplyRestoreAsync(
            ratingSummaryRepository, review, utcNow, cancellationToken);
        if (projected.IsError) return projected.Errors;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return review;
    }
}
