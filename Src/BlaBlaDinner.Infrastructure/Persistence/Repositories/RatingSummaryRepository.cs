using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate;
using BlaBlaDinner.Domain.Reviews.RatingSummaryAggregate.ValueObjects;
using BlaBlaDinner.Domain.Reviews.Shared;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class RatingSummaryRepository(BlaBlaDinnerDbContext dbContext) : IRatingSummaryRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task<RatingSummary?> FindBySubjectAsync(
        SubjectRef subject, CancellationToken cancellationToken = default)
    {
        var id = SummaryId.Create(subject.Type, subject.Id);
        if (id.IsError) return null;

        return await _dbContext.RatingSummaries
            .SingleOrDefaultAsync(summary => summary.Id == id.Value, cancellationToken);
    }

    public async Task AddAsync(
        RatingSummary summary, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(summary, cancellationToken);
    }

    public Task SaveAsync(
        RatingSummary summary, int expectedVersion, CancellationToken cancellationToken = default)
    {
        _dbContext.Update(summary);
        _dbContext.Entry(summary).Property(value => value.Version).OriginalValue = expectedVersion;
        return Task.CompletedTask;
    }
}
