using System.Globalization;
using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Application.Reviews.Common;
using BlaBlaDinner.Domain.Common.Errors;
using BlaBlaDinner.Domain.Common.Models;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Queries.ListReviews;

/// <summary>
/// Public keyset page over PUBLISHED reviews for a subject. ADMIN callers can request HIDDEN via
/// the status parameter; the API layer is responsible for authorising that.
/// </summary>
public class ListReviewsQueryHandler(IReviewRepository reviewRepository)
    : IRequestHandler<ListReviewsQuery, ErrorOr<ListReviewsResult>>
{
    private const int DefaultLimit = 20;
    private const int MaxLimit = 100;

    public async Task<ErrorOr<ListReviewsResult>> Handle(
        ListReviewsQuery request,
        CancellationToken cancellationToken)
    {
        var subject = ReviewSubjectParser.Parse(request.SubjectType, request.SubjectId);
        if (subject.IsError) return subject.Errors;

        var status = Enumeration.FromName<ReviewStatus>(request.Status ?? ReviewStatus.Published.Name);
        if (status.IsError) return status.Errors;

        var limit = Math.Clamp(request.Limit ?? DefaultLimit, 1, MaxLimit);

        DateTime? cursorAt = null;
        if (!string.IsNullOrWhiteSpace(request.Cursor))
        {
            if (!DateTime.TryParseExact(
                    request.Cursor, "O", CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out var parsedAt))
            {
                return Errors.Review.Invalid("Cursor", "Cursor is malformed.");
            }

            cursorAt = parsedAt;
        }

        var page = await reviewRepository.ListBySubjectAsync(
            subject.Value, status.Value, limit + 1, cursorAt, cancellationToken);

        var hasMore = page.Count > limit;
        var items = page.Take(limit).ToList();
        var nextCursor = hasMore && items.Count > 0
            ? EncodeCursor(items[^1])
            : null;

        return new ListReviewsResult(items, nextCursor, limit);
    }

    private static string EncodeCursor(Review review) =>
        review.SubmittedAtUtc.ToString("O", CultureInfo.InvariantCulture);
}
