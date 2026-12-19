using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Commands.ReportReview;

/// <summary>Any authenticated user may flag a review; a report never changes its published state.</summary>
public class ReportReviewCommandHandler(
    IReviewRepository reviewRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider) : IRequestHandler<ReportReviewCommand, ErrorOr<Review>>
{
    public async Task<ErrorOr<Review>> Handle(
        ReportReviewCommand request,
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
        var report = review.Report(request.ActorUserId, request.Reason, dateTimeProvider.UtcNow);
        if (report.IsError) return report.Errors;

        await reviewRepository.SaveAsync(review, expectedVersion, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return review;
    }
}
