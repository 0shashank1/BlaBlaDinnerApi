using BlaBlaDinner.Application.Common.Interfaces.Persistence;

namespace BlaBlaDinner.Infrastructure.Persistence;

public class UnitOfWork(BlaBlaDinnerDbContext dbContext) : IUnitOfWork
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return _dbContext.SaveChangesAsync(cancellationToken);
    }
}
