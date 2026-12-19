using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Commands.SubmitReview;

public record SubmitReviewCommand(
    Guid ActorUserId,
    Guid BookingId,
    Guid SlotId,
    string SubjectType,
    Guid SubjectId,
    int Overall,
    IReadOnlyList<ReviewCriterionData>? Criteria,
    string? Title,
    string Body) : IRequest<ErrorOr<Review>>;
