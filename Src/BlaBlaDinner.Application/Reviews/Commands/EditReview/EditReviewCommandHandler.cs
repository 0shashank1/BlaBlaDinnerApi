using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Commands.EditReview;

/// <summary>I-REV-8: author only, within 48 hours, while PUBLISHED. The rating summary replaces
/// the old score using idempotent per-version keys.</summary>
public class EditReviewCommandHandler(
    IReviewRepository reviewRepository,
    IRatingSummaryRepository ratingSummaryRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<EditReviewCommand, ErrorOr<Review>>
{
    public async Task<ErrorOr<Review>> Handle(
        EditReviewCommand request,
        CancellationToken cancellationToken)
    {
        var reviewId = ReviewId.Create(request.ReviewId);
        if (reviewId.IsError) return reviewId.Errors;

        var review = await reviewRepository.FindByIdAsync(reviewId.Value, cancellationToken);
        if (review is null)
        {
            return Errors.Common.NotFound("Review.NotFound", "Review was not found.");
        }

        var overall = RatingScore.Create(request.Overall);
        if (overall.IsError) return overall.Errors;

        var criteria = ReviewCriteriaParser.Parse(request.Criteria);
        if (criteria.IsError) return criteria.Errors;

        var text = ReviewText.Create(request.Title, request.Body);
        if (text.IsError) return text.Errors;

        var oldScore = review.Rating.Overall.Value;
        var expectedVersion = review.Version;
        var utcNow = dateTimeProvider.UtcNow;

        var edit = review.Edit(
            overall.Value, criteria.Value, text.Value, request.ActorUserId, utcNow);
        if (edit.IsError) return edit.Errors;

        await reviewRepository.SaveAsync(review, expectedVersion, cancellationToken);

        var projected = await RatingSummaryProjector.ApplyEditAsync(
            ratingSummaryRepository, review, oldScore, utcNow, cancellationToken);
        if (projected.IsError) return projected.Errors;

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return review;
    }
}
