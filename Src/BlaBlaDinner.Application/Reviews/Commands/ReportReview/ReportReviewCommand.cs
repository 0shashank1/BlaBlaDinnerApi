using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Commands.ReportReview;

public record ReportReviewCommand(Guid ActorUserId, Guid ReviewId, string Reason)
    : IRequest<ErrorOr<Review>>;
