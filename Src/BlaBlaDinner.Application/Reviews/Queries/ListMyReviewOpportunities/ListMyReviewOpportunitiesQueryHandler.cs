using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Queries.ListMyReviewOpportunities;

public class ListMyReviewOpportunitiesQueryHandler(
    IReviewOpportunityRepository opportunityRepository)
    : IRequestHandler<ListMyReviewOpportunitiesQuery, ErrorOr<IReadOnlyList<ReviewOpportunity>>>
{
    public async Task<ErrorOr<IReadOnlyList<ReviewOpportunity>>> Handle(
        ListMyReviewOpportunitiesQuery request,
        CancellationToken cancellationToken)
    {
        var opportunities = await opportunityRepository.ListByReviewerAsync(
            request.ActorUserId, cancellationToken);

        return opportunities.OrderByDescending(opportunity => opportunity.Window.ClosesAtUtc).ToList();
    }
}
