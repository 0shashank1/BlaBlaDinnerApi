using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace BlaBlaDinner.Infrastructure.Persistence.Repositories;

public class MenuRepository(BlaBlaDinnerDbContext dbContext) : IMenuRepository
{
    private readonly BlaBlaDinnerDbContext _dbContext = dbContext;

    public async Task<Menu?> FindByIdAsync(MenuId menuId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Menus
            .SingleOrDefaultAsync(menu => menu.Id == menuId, cancellationToken);
    }

    public async Task<IReadOnlyList<Menu>> ListByHostAsync(HostId hostId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.Menus
            .AsNoTracking()
            .Where(menu => menu.HostId == hostId)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Menu menu, CancellationToken cancellationToken = default)
    {
        await _dbContext.AddAsync(menu, cancellationToken);
    }

    public Task SaveAsync(Menu menu, int expectedVersion, CancellationToken cancellationToken = default)
    {
        _dbContext.Update(menu);
        _dbContext.Entry(menu).Property(value => value.Version).OriginalValue = expectedVersion;
        return Task.CompletedTask;
    }
}
