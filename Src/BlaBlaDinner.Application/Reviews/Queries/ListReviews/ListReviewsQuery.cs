using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Reviews.Queries.ListReviews;

public record ListReviewsQuery(
    string SubjectType,
    Guid SubjectId,
    string? Status,
    int? Limit,
    string? Cursor) : IRequest<ErrorOr<ListReviewsResult>>;

public record ListReviewsResult(
    IReadOnlyList<Review> Items,
    string? NextCursor,
    int Limit);
