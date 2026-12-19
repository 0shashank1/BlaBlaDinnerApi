using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.HideReview;

public record HideReviewCommand(
    Guid ActorUserId,
    Guid ReviewId,
    string Reason) : IRequest<ErrorOr<Review>>;
