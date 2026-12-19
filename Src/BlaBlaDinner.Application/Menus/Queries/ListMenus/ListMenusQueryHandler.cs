using BlaBlaDinner.Application.Common.Interfaces.Persistence;
using BlaBlaDinner.Domain.Menu.MenuAggregate;
using BlaBlaDinner.Domain.Menu.MenuAggregate.ValueObjects;
using ErrorOr;
using MediatR;

namespace BlaBlaDinner.Application.Menus.Queries.ListMenus;

public class ListMenusQueryHandler(IMenuRepository menuRepository)
    : IRequestHandler<ListMenusQuery, ErrorOr<IReadOnlyList<Menu>>>
{
    private readonly IMenuRepository _menuRepository = menuRepository;

    public async Task<ErrorOr<IReadOnlyList<Menu>>> Handle(ListMenusQuery request, CancellationToken cancellationToken)
    {
        var hostId = HostId.Create(request.ActorUserId);
        if (hostId.IsError)
        {
            return hostId.Errors;
        }

        var menus = await _menuRepository.ListByHostAsync(hostId.Value, cancellationToken);
        return menus.OrderByDescending(m => m.UpdatedAtUtc).ToList();
    }
}
