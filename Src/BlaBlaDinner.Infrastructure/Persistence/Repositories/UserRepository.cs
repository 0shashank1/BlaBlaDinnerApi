using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.UserAggregate;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class UserRepository(BlaBlaDinnerDbContext dbContext) : IUserRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(user, cancellationToken);
    }

    public async Task<User?> GetUserByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Users.SingleOrDefaultAsync(u => u.Email == email, cancellationToken);
    }
}
