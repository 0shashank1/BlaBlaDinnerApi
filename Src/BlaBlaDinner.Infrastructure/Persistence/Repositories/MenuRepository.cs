using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Menu.MenuAggregate;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class MenuRepository(BlaBlaDinnerDbContext dbContext) : IMenuRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task AddAsync(Menu menu, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(menu, cancellationToken);
    }
}
