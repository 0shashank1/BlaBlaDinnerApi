using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.Enums;
using BlaBlaDinner.Domain.Dinner.DinnerAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;
using DinnerRoot = BlaBlaDinner.Domain.Dinner.DinnerAggregate.Dinner;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class DinnerRepository(BlaBlaDinnerDbContext dbContext) : IDinnerRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public DinnerId NextId() => DinnerId.CreateUnique();

    public async Task<DinnerRoot?> FindByIdAsync(DinnerId dinnerId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Dinners
            .SingleOrDefaultAsync(dinner => dinner.Id == dinnerId, cancellationToken);
    }

    public async Task<IReadOnlyList<DinnerRoot>> ListByHostAsync(HostId hostId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Dinners
            .AsNoTracking()
            .Where(dinner => dinner.HostId == hostId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<DinnerRoot>> ListPublishedAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Dinners
            .AsNoTracking()
            .Where(dinner => dinner.Status == DinnerStatus.Published || dinner.Status == DinnerStatus.BookingClosed)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(DinnerRoot dinner, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(dinner, cancellationToken);
    }

    public Task SaveAsync(DinnerRoot dinner, int expectedVersion, CancellationToken cancellationToken = default)
    {
        _dbContext.Update(dinner);
        _dbContext.Entry(dinner).Property(value => value.Version).OriginalValue = expectedVersion;
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<DinnerRoot>> FindPublishedEndingBeforeAsync(DateTime endBeforeUtc, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Dinners
            .Where(dinner => dinner.Status == DinnerStatus.Published
                && dinner.Schedule != null
                && dinner.Schedule.EndAtUtc < endBeforeUtc)
            .ToListAsync(cancellationToken);
    }
}
