using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Queries;

/// <summary>
/// SQL-translatable query shape for review listing. Kept separate from the repository so it can
/// be validated against the Npgsql provider with <see cref="Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToQueryString"/>.
/// </summary>
public static class ReviewQueryBuilder
{
    public static IQueryable<Review> ListBySubject(
        IQueryable<Review> source,
        SubjectRef subject,
        ReviewStatus status,
        int limit,
        DateTime? cursorSubmittedAtUtc)
    {
        var query = source
            .AsNoTracking()
            .Where(review =>
                review.Subject.Type == subject.Type &&
                review.Subject.Id == subject.Id &&
                review.Status == status);

        // Keyset on the high-resolution submission timestamp; Id is the deterministic tiebreaker.
        // The Npgsql provider cannot translate Guid.CompareTo or Id.Value in an ordering, but it
        // does translate the owned Id itself to the uuid column.
        if (cursorSubmittedAtUtc is { } cursorAt)
        {
            query = query.Where(review => review.SubmittedAtUtc < cursorAt);
        }

        return query
            .OrderByDescending(review => review.SubmittedAtUtc)
            .ThenByDescending(review => review.Id)
            .Take(limit);
    }
}
