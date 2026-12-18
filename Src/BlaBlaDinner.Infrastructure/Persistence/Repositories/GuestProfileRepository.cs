using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate;
using BlaBlaDinner.Domain.Profiles.GuestProfileAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public sealed class GuestProfileRepository(BlaBlaDinnerDbContext dbContext) : IGuestProfileRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task<GuestProfile?> FindByIdAsync(
        GuestId guestId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.GuestProfiles.SingleOrDefaultAsync(profile => profile.Id == guestId, cancellationToken);

    public async Task AddAsync(
        GuestProfile profile,
        CancellationToken cancellationToken = default) =>
        await _dbContext.AddAsync(profile, cancellationToken);

    public Task SaveAsync(
        GuestProfile profile,
        int expectedVersion,
        CancellationToken cancellationToken = default)
    {
        // Update marks owned value objects (home base, reliability, rating) as modified too.
        _dbContext.Update(profile);
        _dbContext.Entry(profile).Property(value => value.Version).OriginalValue = expectedVersion;
        return Task.CompletedTask;
    }
}
