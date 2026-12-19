using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

public interface IMenuRepository
{
    Task<Menu?> FindByIdAsync(MenuId menuId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Menu>> ListByHostAsync(HostId hostId, CancellationToken cancellationToken = default);

    Task AddAsync(Menu menu, CancellationToken cancellationToken = default);

    Task SaveAsync(Menu menu, int expectedVersion, CancellationToken cancellationToken = default);
}
