using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Commands.ReplyToReview;

/// <summary>I-REV-7: a single public reply, only from the subject owner.</summary>
public class ReplyToReviewCommandHandler(
    IReviewRepository reviewRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<ReplyToReviewCommand, ErrorOr<Review>>
{
    public async Task<ErrorOr<Review>> Handle(
        ReplyToReviewCommand request,
        CancellationToken cancellationToken)
    {
        var reviewId = ReviewId.Create(request.ReviewId);
        if (reviewId.IsError) return reviewId.Errors;

        var review = await reviewRepository.FindByIdAsync(reviewId.Value, cancellationToken);
        if (review is null)
        {
            return Errors.Common.NotFound("Review.NotFound", "Review was not found.");
        }

        var expectedVersion = review.Version;
        var reply = review.ReplyToReview(
            request.ActorUserId, request.Body, dateTimeProvider.UtcNow);
        if (reply.IsError) return reply.Errors;

        await reviewRepository.SaveAsync(review, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return review;
    }
}
