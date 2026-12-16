using BlaBlaDinner.Domain.Menu.MenuAggregate.Enums;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using MenuRoot = BlaBlaDinner.Domain.Menu.MenuAggregate.Menu;

namespace BlaBlaDinner.Domain.Menu;

/// <summary>
/// Persistence port for the Menu aggregate. Declared in the domain layer; implemented by
/// infrastructure. Save uses optimistic concurrency through <paramref name="expectedVersion"/>.
/// </summary>
public interface IMenuRepository
{
    MenuId NextId();

    Task<MenuRoot?> FindByIdAsync(MenuId menuId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<MenuRoot>> FindByHostAsync(
        HostId hostId,
        MenuStatus? status = null,
        CancellationToken cancellationToken = default);

    Task SaveAsync(MenuRoot menu, int expectedVersion, CancellationToken cancellationToken = default);
}
