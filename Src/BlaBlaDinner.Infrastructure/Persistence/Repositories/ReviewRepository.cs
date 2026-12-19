using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Reviews.ReviewAggregate;
using BlaBlaDinner.Domain.Reviews.Shared;
using BlaBlaDinner.Infrastructure.Persistence.Queries;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class ReviewRepository(BlaBlaDinnerDbContext dbContext) : IReviewRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task<Review?> FindByIdAsync(
        ReviewId reviewId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Reviews
            .SingleOrDefaultAsync(review => review.Id == reviewId, cancellationToken);
    }

    public async Task<bool> ExistsByBookingAndSubjectAsync(
        BookingId bookingId,
        SubjectType subjectType,
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Reviews
            .AnyAsync(
                review => review.BookingId == bookingId && review.Subject.Type == subjectType,
                cancellationToken);
    }

    public async Task<IReadOnlyList<Review>> ListBySubjectAsync(
        SubjectRef subject,
        ReviewStatus status,
        int limit,
        DateTime? cursorSubmittedAtUtc,
        CancellationToken cancellationToken = default)
    {
        var query = ReviewQueryBuilder.ListBySubject(
            _dbContext.Reviews, subject, status, limit, cursorSubmittedAtUtc);

        return await query.ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Review review, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(review, cancellationToken);
    }

    public Task SaveAsync(
        Review review, int expectedVersion, CancellationToken cancellationToken = default)
    {
        _dbContext.Update(review);
        _dbContext.Entry(review).Property(value => value.Version).OriginalValue = expectedVersion;
        return Task.CompletedTask;
    }
}
