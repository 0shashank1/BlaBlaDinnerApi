using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Common.Interfaces.Services;
using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Queries.GetRatingSummary;

/// <summary>A subject without reviews reads as a zeroed summary rather than a 404.</summary>
public class GetRatingSummaryQueryHandler(
    IRatingSummaryRepository ratingSummaryRepository,
    IDateTimeProvider dateTimeProvider)
    : IRequestHandler<GetRatingSummaryQuery, ErrorOr<RatingSummary>>
{
    public async Task<ErrorOr<RatingSummary>> Handle(
        GetRatingSummaryQuery request,
        CancellationToken cancellationToken)
    {
        var subject = ReviewSubjectParser.Parse(request.SubjectType, request.SubjectId);
        if (subject.IsError) return subject.Errors;

        var summary = await ratingSummaryRepository.FindBySubjectAsync(
            subject.Value, cancellationToken);
        if (summary is not null) return summary;

        var empty = RatingSummary.Create(subject.Value, dateTimeProvider.UtcNow);
        if (empty.IsError) return empty.Errors;
        return empty.Value;
    }
}
