using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Commands.ReplyToReview;

public record ReplyToReviewCommand(Guid ActorUserId, Guid ReviewId, string Body)
    : IRequest<ErrorOr<Review>>;
