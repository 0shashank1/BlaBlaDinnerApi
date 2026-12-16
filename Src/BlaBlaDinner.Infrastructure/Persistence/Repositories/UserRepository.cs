using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate;
using BlaBlaDinner.Domain.IdentityAndAccess.UserAccountAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class UserRepository(BlaBlaDinnerDbContext dbContext) : IUserRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task AddAsync(UserAccount user, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(user, cancellationToken);
    }

    public async Task<UserAccount?> GetUserByEmailAsync(
        string email,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = EmailAddress.Rehydrate(email);
        return await _dbContext.UserAccounts
            .SingleOrDefaultAsync(account => account.Email == normalizedEmail, cancellationToken);
    }
}
