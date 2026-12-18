using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public sealed class UserAccountRepository(BlaBlaDinnerDbContext dbContext) : IUserAccountRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public UserId NextId() => UserId.CreateUnique();

    public async Task<UserAccount?> FindByIdAsync(
        UserId userId,
        CancellationToken cancellationToken = default) =>
        await _dbContext.UserAccounts
            .Include(account => account.Sessions)
            .SingleOrDefaultAsync(account => account.Id == userId, cancellationToken);

    public async Task<UserAccount?> FindByEmailAsync(
        EmailAddress email,
        CancellationToken cancellationToken = default) =>
        await _dbContext.UserAccounts
            .Include(account => account.Sessions)
            .SingleOrDefaultAsync(account => account.Email == email, cancellationToken);

    public async Task<bool> ExistsByEmailAsync(
        EmailAddress email,
        CancellationToken cancellationToken = default) =>
        await _dbContext.UserAccounts.AnyAsync(account => account.Email == email, cancellationToken);

    public async Task AddAsync(
        UserAccount account,
        CancellationToken cancellationToken = default) =>
        await _dbContext.AddAsync(account, cancellationToken);

    public Task SaveAsync(
        UserAccount account,
        int expectedVersion,
        CancellationToken cancellationToken = default)
    {
        var entry = _dbContext.Entry(account);
        entry.Property(value => value.Version).OriginalValue = expectedVersion;
        entry.State = EntityState.Modified;
        return Task.CompletedTask;
    }
}
