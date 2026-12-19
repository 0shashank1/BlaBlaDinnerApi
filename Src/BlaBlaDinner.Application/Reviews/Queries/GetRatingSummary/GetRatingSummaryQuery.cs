using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Queries.GetRatingSummary;

public record GetRatingSummaryQuery(string SubjectType, Guid SubjectId)
    : IRequest<ErrorOr<RatingSummary>>;
