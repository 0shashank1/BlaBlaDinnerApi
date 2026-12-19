using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Admin.Commands.RestoreReview;

public record RestoreReviewCommand(Guid ActorUserId, Guid ReviewId)
    : IRequest<ErrorOr<Review>>;
