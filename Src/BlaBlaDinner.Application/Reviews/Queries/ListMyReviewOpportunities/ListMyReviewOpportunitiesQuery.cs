using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Queries.ListMyReviewOpportunities;

public record ListMyReviewOpportunitiesQuery(Guid ActorUserId)
    : IRequest<ErrorOr<IReadOnlyList<ReviewOpportunity>>>;
