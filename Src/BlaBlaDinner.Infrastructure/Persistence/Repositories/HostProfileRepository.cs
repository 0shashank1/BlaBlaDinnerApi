using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate;
using BlaBlaDinner.Domain.Profiles.HostProfileAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public sealed class HostProfileRepository(BlaBlaDinnerDbContext dbContext) : IHostProfileRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task<HostProfile?> FindByIdAsync(
        HostId hostId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.HostProfiles.SingleOrDefaultAsync(profile => profile.Id == hostId, cancellationToken);

    public async Task AddAsync(
        HostProfile profile,
        CancellationToken cancellationToken = default) =>
        await _dbContext.AddAsync(profile, cancellationToken);

    public Task SaveAsync(
        HostProfile profile,
        int expectedVersion,
        CancellationToken cancellationToken = default)
    {
        // Update marks owned value objects (home base, verification, rating) as modified too.
        _dbContext.Update(profile);
        _dbContext.Entry(profile).Property(value => value.Version).OriginalValue = expectedVersion;
        return Task.CompletedTask;
    }
}
