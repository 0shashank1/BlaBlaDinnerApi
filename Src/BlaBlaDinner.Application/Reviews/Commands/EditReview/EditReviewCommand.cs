using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Commands.EditReview;

public record EditReviewCommand(
    Guid ActorUserId,
    Guid ReviewId,
    int Overall,
    IReadOnlyList<ReviewCriterionData>? Criteria,
    string? Title,
    string Body) : IRequest<ErrorOr<Review>>;
