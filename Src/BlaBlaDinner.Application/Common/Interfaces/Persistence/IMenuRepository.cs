using BlaBlaDinner.Domain.Menu.MenuAggregate;

namespace BlaBlaDinner.Application.Common.Interfaces.Persistence;

public interface IMenuRepository
{
    Task AddAsync(Menu menu, CancellationToken cancellationToken = default);
}
