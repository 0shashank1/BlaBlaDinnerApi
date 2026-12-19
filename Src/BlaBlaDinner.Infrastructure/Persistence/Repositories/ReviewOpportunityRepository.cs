using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate;
using BlaBlaDinner.Domain.Reviews.ReviewOpportunityAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class ReviewOpportunityRepository(BlaBlaDinnerDbContext dbContext)
    : IReviewOpportunityRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task<ReviewOpportunity?> FindByBookingIdAsync(
        BookingId bookingId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ReviewOpportunities
            .SingleOrDefaultAsync(
                opportunity => opportunity.BookingId == bookingId, cancellationToken);
    }

    public async Task<IReadOnlyList<ReviewOpportunity>> ListByReviewerAsync(
        Guid reviewerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ReviewOpportunities
            .Where(opportunity => opportunity.Slots.Any(slot => slot.Reviewer.UserId == reviewerId))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ReviewOpportunity>> FindOpenClosingBeforeAsync(
        DateTime closesBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await _dbContext.ReviewOpportunities
            .Where(opportunity =>
                opportunity.Window.ClosesAtUtc <= closesBeforeUtc &&
                opportunity.Slots.Any(slot => slot.Status == SlotStatus.Open))
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(
        ReviewOpportunity opportunity, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(opportunity, cancellationToken);
    }

    public Task SaveAsync(
        ReviewOpportunity opportunity,
        int expectedVersion,
        CancellationToken cancellationToken = default)
    {
        _dbContext.Update(opportunity);
        _dbContext.Entry(opportunity).Property(value => value.Version).OriginalValue = expectedVersion;
        return Task.CompletedTask;
    }
}
